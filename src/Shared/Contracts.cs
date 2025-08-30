namespace Shared.Contracts;

public record EventMessage(
    string EventType,
    string CustomerId,
    decimal Amount,
    string SourceService,
    DateTime TimestampUtc,
    Dictionary<string,string>? AdditionalFields = null
);

public record AggregationRule(decimal ThresholdAmount, int PointsPerThreshold);

public record AggregationConfig(
    string ProviderServiceName,
    string SubscriberServiceName,
    string Owner,
    string SubscriberKey,
    string EventType,
    Dictionary<string,string>? Filters,
    AggregationRule Rule
);

public record PointsMessage(
    string SubscriberServiceName,
    string SubscriberKey,
    string CustomerId,
    int Points,
    string FromEventType,
    string SourceService,
    DateTime TimestampUtc
);
