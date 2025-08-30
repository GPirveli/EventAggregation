namespace Shared.Options;

public class RabbitMqOptions
{
    public string HostName { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string EventsQueue { get; set; } = "";
    public string ConfigQueue { get; set; } = "";
    public string PointsQueue { get; set; } = "";
}

public class MongoOptions
{
    public string ConnectionString { get; set; } = "";
    public string Database { get; set; } = "";
    public string ConfigCollection { get; set; } = "";
}

public class RedisOptions
{
    public string ConnectionString { get; set; } = "";
    public string RemainderKeyPrefix { get; set; } = "";
}

public class ProducerOptions
{
    public string ServiceName { get; set; } = "";
    public List<string> AllowedEventTypes { get; set; } = new();
    public List<string> AllowedChannels { get; set; } = new();
    public List<string> AllowedCountries { get; set; } = new();
}

public class SampleConfigOptions
{
    public string Owner { get; set; } = "";
    public string SubscriberServiceName { get; set; } = "";
    public string SubscriberKey { get; set; } = "";
    public string EventType { get; set; } = "";
    public Dictionary<string,string> Filters { get; set; } = new();
    public decimal ThresholdAmount { get; set; }
    public int PointsPerThreshold { get; set; }
}

public class SubscriberStoreOptions
{
    public string PostgresConnection { get; set; } = "";
    public string TableName { get; set; } = "";
    public int MaxRows { get; set; } = 100;
}
