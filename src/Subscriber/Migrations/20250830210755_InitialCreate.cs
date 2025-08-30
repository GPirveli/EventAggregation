using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Subscriber.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var tableName = Environment.GetEnvironmentVariable("SubscriberStore:TableName") ?? "points_awarded";
            migrationBuilder.Sql($@"
CREATE TABLE IF NOT EXISTS ""{tableName}"" (
  id BIGSERIAL PRIMARY KEY,
  customer_id TEXT NOT NULL,
  subscriber_service TEXT NOT NULL,
  subscriber_key TEXT NOT NULL,
  points INT NOT NULL,
  event_type TEXT NOT NULL,
  source_service TEXT NOT NULL,
  ts TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_points_customer ON ""{tableName}"" (customer_id, subscriber_service, subscriber_key);
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var tableName = Environment.GetEnvironmentVariable("SubscriberStore:TableName") ?? "points_awarded";
            migrationBuilder.Sql($@"DROP TABLE IF EXISTS ""{tableName}"";");
        }
    }
}
