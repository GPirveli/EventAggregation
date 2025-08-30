using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shared.Options;

namespace Subscriber.Data;

public class PointsDbContext : DbContext
{
    private readonly SubscriberStoreOptions _store;
    public PointsDbContext(DbContextOptions<PointsDbContext> options, IOptions<SubscriberStoreOptions> store)
        : base(options) => _store = store.Value;

    public DbSet<PointsAwarded> PointsAwarded => Set<PointsAwarded>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<PointsAwarded>();
        e.ToTable(_store.TableName);
        e.HasKey(x => x.Id);
        e.Property(x => x.CustomerId).IsRequired();
        e.Property(x => x.SubscriberService).IsRequired();
        e.Property(x => x.SubscriberKey).IsRequired();
        e.Property(x => x.Points).IsRequired();
        e.Property(x => x.EventType).IsRequired();
        e.Property(x => x.SourceService).IsRequired();
        e.Property(x => x.Ts).IsRequired();
        e.HasIndex(x => new { x.CustomerId, x.SubscriberService, x.SubscriberKey });
    }
}
