using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using StackExchange.Redis;
using Shared.Options;
using Shared.Messaging;
using Shared.Util;
using Shared.Contracts;
using Subscriber.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<SubscriberStoreOptions>(builder.Configuration.GetSection("SubscriberStore"));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection("Redis"));
builder.Services.AddSingleton<RabbitMqFactory>();

builder.Services.AddDbContext<PointsDbContext>((sp, opts) =>
{
    var store = sp.GetRequiredService<IOptions<SubscriberStoreOptions>>().Value;
    opts.UseNpgsql(store.PostgresConnection);
});

var app = builder.Build();

// Ensure schema exists (no migrations required for the task runner)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PointsDbContext>();
    await db.Database.MigrateAsync();
}

var mq = app.Services.GetRequiredService<RabbitMqFactory>();
var mqOpt = app.Services.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
var storeOpt = app.Services.GetRequiredService<IOptions<SubscriberStoreOptions>>().Value;
var redisOpt = app.Services.GetRequiredService<IOptions<RedisOptions>>().Value;

var redis = ConnectionMultiplexer.Connect(redisOpt.ConnectionString);
var redisDb = redis.GetDatabase();

using var conn = mq.Create();
using var channel = conn.CreateModel();
channel.QueueDeclare(mqOpt.PointsQueue, true, false, false, null);

app.MapGet("/", () => Results.Ok(new { ok = true }));

app.MapGet("/points", async (string? customerId, PointsDbContext db) =>
{
    var q = db.PointsAwarded.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(customerId))
        q = q.Where(x => x.CustomerId == customerId);

    var rows = await q
        .GroupBy(x => new { x.CustomerId, x.SubscriberService, x.SubscriberKey })
        .Select(g => new {
            g.Key.CustomerId,
            g.Key.SubscriberService,
            g.Key.SubscriberKey,
            TotalPoints = g.Sum(x => x.Points)
        })
        .OrderByDescending(x => x.TotalPoints)
        .Take(storeOpt.MaxRows)
        .ToListAsync();

    return Results.Ok(rows);
});

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.Received += async (ch, ea) =>
{
    try
    {
        var msg = JsonUtil.Deserialize<PointsMessage>(Encoding.UTF8.GetString(ea.Body.ToArray()));
        if (msg is null) { channel.BasicAck(ea.DeliveryTag, false); return; }

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PointsDbContext>();
        db.PointsAwarded.Add(new PointsAwarded {
            CustomerId = msg.CustomerId,
            SubscriberService = msg.SubscriberServiceName,
            SubscriberKey = msg.SubscriberKey,
            Points = msg.Points,
            EventType = msg.FromEventType,
            SourceService = msg.SourceService,
            Ts = msg.TimestampUtc
        });
        await db.SaveChangesAsync();

        string cacheKey = $"{redisOpt.RemainderKeyPrefix}:total:{msg.SubscriberServiceName}:{msg.SubscriberKey}:{msg.CustomerId}";
        await redisDb.StringIncrementAsync(cacheKey, msg.Points);
        await redisDb.KeyExpireAsync(cacheKey, TimeSpan.FromHours(2));

        channel.BasicAck(ea.DeliveryTag, false);
    }
    catch
    {
        channel.BasicNack(ea.DeliveryTag, false, true);
    }
};
channel.BasicConsume(mqOpt.PointsQueue, autoAck: false, consumer: consumer);

app.Run();
