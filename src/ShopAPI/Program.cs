using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shared.Messaging;
using Shared.Options;
using Shared.Contracts;
using Shared.Util;
using System.Text;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<ProducerOptions>(builder.Configuration.GetSection("Producer"));
builder.Services.Configure<SampleConfigOptions>(builder.Configuration.GetSection("SampleConfig"));
builder.Services.AddSingleton<RabbitMqFactory>();

var app = builder.Build();

var mq = app.Services.GetRequiredService<RabbitMqFactory>();
var mqOpt = app.Services.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
var prodOpt = app.Services.GetRequiredService<IOptions<ProducerOptions>>().Value;
var sampleOpt = app.Services.GetRequiredService<IOptions<SampleConfigOptions>>().Value;

using var conn = mq.Create();
using var channel = conn.CreateModel();
channel.QueueDeclare(queue: mqOpt.EventsQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);
channel.QueueDeclare(queue: mqOpt.ConfigQueue, durable: true, exclusive: false, autoDelete: false, arguments: null);

app.MapGet("/", () => Results.Ok(new { service = prodOpt.ServiceName, ok = true }));

app.MapPost("/emit", (int? count) =>
{
    int n = count ?? 10;
    var rnd = new Random();

    for (int i = 0; i < n; i++)
    {
        string type = prodOpt.AllowedEventTypes[rnd.Next(prodOpt.AllowedEventTypes.Count)];
        decimal amount = rnd.Next(5, 200);
        var ev = new EventMessage(
            EventType: type,
            CustomerId: rnd.Next(1000, 9999).ToString(),
            Amount: amount,
            SourceService: prodOpt.ServiceName,
            TimestampUtc: DateTime.UtcNow,
            AdditionalFields: new Dictionary<string, string> {
                ["channel"] = prodOpt.AllowedChannels[rnd.Next(prodOpt.AllowedChannels.Count)],
                ["country"] = prodOpt.AllowedCountries[rnd.Next(prodOpt.AllowedCountries.Count)]
            }
        );
        channel.BasicPublish(exchange: "", routingKey: mqOpt.EventsQueue, basicProperties: null, body: Encoding.UTF8.GetBytes(JsonUtil.Serialize(ev)));
    }
    return Results.Ok(new { published = n });
});

app.MapPost("/config", (AggregationConfig cfg) =>
{
    var fixedCfg = cfg with { ProviderServiceName = string.IsNullOrWhiteSpace(cfg.ProviderServiceName) ? prodOpt.ServiceName : cfg.ProviderServiceName };
    channel.BasicPublish(exchange: "", routingKey: mqOpt.ConfigQueue, basicProperties: null, body: Encoding.UTF8.GetBytes(JsonUtil.Serialize(fixedCfg)));
    return Results.Ok(new { sent = true, config = fixedCfg });
});

app.MapGet("/sample-config", () =>
{
    var cfg = new AggregationConfig(
        ProviderServiceName: prodOpt.ServiceName,
        SubscriberServiceName: sampleOpt.SubscriberServiceName,
        Owner: sampleOpt.Owner,
        SubscriberKey: sampleOpt.SubscriberKey,
        EventType: sampleOpt.EventType,
        Filters: sampleOpt.Filters,
        Rule: new AggregationRule(sampleOpt.ThresholdAmount, sampleOpt.PointsPerThreshold)
    );
    return Results.Ok(cfg);
});

app.Run();
