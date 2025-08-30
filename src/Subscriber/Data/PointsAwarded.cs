namespace Subscriber.Data;
public class PointsAwarded
{
    public long Id { get; set; }
    public string CustomerId { get; set; } = null!;
    public string SubscriberService { get; set; } = null!;
    public string SubscriberKey { get; set; } = null!;
    public int Points { get; set; }
    public string EventType { get; set; } = null!;
    public string SourceService { get; set; } = null!;
    public DateTime Ts { get; set; }
}
