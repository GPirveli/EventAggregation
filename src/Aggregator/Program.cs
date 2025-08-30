using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Http;
using MongoDB.Driver;
using StackExchange.Redis;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using Shared.Util;
using Shared.Contracts;
using Shared.Options;
using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<MongoOptions>(builder.Configuration.GetSection("Mongo"));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection("Redis"));
builder.Services.AddSingleton<RabbitMqFactory>();

var app = builder.Build();

var mq = app.Services.GetRequiredService<RabbitMqFactory>();
var mqOpt = app.Services.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
var mongoOpt = app.Services.GetRequiredService<IOptions<MongoOptions>>().Value;
var redisOpt = app.Services.GetRequiredService<IOptions<RedisOptions>>().Value;

var mongo = new MongoClient(mongoOpt.ConnectionString);
var db = mongo.GetDatabase(mongoOpt.Database);
var cfgCol = db.GetCollection<AggregationConfig>(mongoOpt.ConfigCollection);

var redis = ConnectionMultiplexer.Connect(redisOpt.ConnectionString);
var redisDb = redis.GetDatabase();

using var conn = mq.Create();
using var channel = conn.CreateModel();
channel.QueueDeclare(mqOpt.EventsQueue, true, false, false, null);
channel.QueueDeclare(mqOpt.ConfigQueue, true, false, false, null);
channel.QueueDeclare(mqOpt.PointsQueue, true, false, false, null);

app.MapGet("/", () => Results.Ok(new { ok = true }));
app.MapGet("/configs", async () => await cfgCol.Find(Builders<AggregationConfig>.Filter.Empty).Limit(100).ToListAsync());

var eventConsumer = new AsyncEventingBasicConsumer(channel);
eventConsumer.Received += async (ch, ea) =>
{
    try
    {
        var ev = JsonUtil.Deserialize<EventMessage>(Encoding.UTF8.GetString(ea.Body.ToArray()));
        if (ev is null) { channel.BasicAck(ea.DeliveryTag, false); return; }

        var filter = Builders<AggregationConfig>.Filter.Eq(x => x.ProviderServiceName, ev.SourceService) &
                     Builders<AggregationConfig>.Filter.Eq(x => x.EventType, ev.EventType);
        var configs = await cfgCol.Find(filter).ToListAsync();

        foreach (var cfg in configs)
        {
            bool pass = cfg.Filters?.All(kv => ev.AdditionalFields?.TryGetValue(kv.Key, out var v) == true &&
                                               v.Equals(kv.Value, StringComparison.OrdinalIgnoreCase)) ?? true;
            if (!pass) continue;

            string remKey = $"{redisOpt.RemainderKeyPrefix}:{cfg.SubscriberServiceName}:{cfg.SubscriberKey}:{cfg.EventType}:{ev.CustomerId}";
            string script = @"
local remKey = KEYS[1]
local amt = tonumber(ARGV[1])
local threshold = tonumber(ARGV[2])
local pointsPer = tonumber(ARGV[3])
local cur = redis.call('GET', remKey)
if not cur then cur = 0 else cur = tonumber(cur) end
local sum = cur + amt
local thresholds = math.floor(sum / threshold)
local points = thresholds * pointsPer
local remainder = sum - thresholds * threshold
redis.call('SET', remKey, remainder)
return points
";
            var result = (long)redisDb.ScriptEvaluate(script, keys: new RedisKey[] { remKey },
                values: new RedisValue[] { (double)ev.Amount, (double)cfg.Rule.ThresholdAmount, cfg.Rule.PointsPerThreshold });
            int points = (int)result;
            if (points > 0)
            {
                var pm = new PointsMessage(cfg.SubscriberServiceName, cfg.SubscriberKey, ev.CustomerId, points, ev.EventType, ev.SourceService, DateTime.UtcNow);
                channel.BasicPublish("", mqOpt.PointsQueue, null, Encoding.UTF8.GetBytes(JsonUtil.Serialize(pm)));
            }
        }
        channel.BasicAck(ea.DeliveryTag, false);
    }
    catch
    {
        channel.BasicNack(ea.DeliveryTag, false, true);
    }
};
channel.BasicConsume(mqOpt.EventsQueue, autoAck: false, consumer: eventConsumer);

var cfgConsumer = new AsyncEventingBasicConsumer(channel);
cfgConsumer.Received += async (ch, ea) =>
{
    try
    {
        var cfg = JsonUtil.Deserialize<AggregationConfig>(Encoding.UTF8.GetString(ea.Body.ToArray()));
        if (cfg is null) { channel.BasicAck(ea.DeliveryTag, false); return; }
        await cfgCol.InsertOneAsync(cfg);
        channel.BasicAck(ea.DeliveryTag, false);
    }
    catch
    {
        channel.BasicNack(ea.DeliveryTag, false, true);
    }
};
channel.BasicConsume(mqOpt.ConfigQueue, autoAck: false, consumer: cfgConsumer);

app.Run();
