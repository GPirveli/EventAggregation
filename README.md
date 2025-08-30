# EventAggregation

- **Producers**: `ShopAPI`, `WalletAPI` emit retail events and send aggregation configs.
- **Aggregator**: applies dynamic filters and threshold→points via Redis; stores configs in Mongo.
- **Subscriber**: **EF Core** to PostgreSQL, **no hardcoded** names/strings (`IOptions<T>` everywhere).

## Run
```bash
docker compose build
docker compose up -d
```
Health:
- ShopAPI → http://localhost:9280/
- WalletAPI → http://localhost:9281/
- Aggregator → http://localhost:9282/
- Subscriber → http://localhost:9283/
- RabbitMQ UI → http://localhost:15672/ (guest/guest)

## Demo
1) Post a config (ShopAPI):
```bash
curl -s http://localhost:9280/sample-config | jq > cfg.json
curl -X POST http://localhost:9280/config -H "Content-Type: application/json" -d @cfg.json
```
2) Emit events:
```bash
curl -X POST "http://localhost:9280/emit?count=200"
curl -X POST "http://localhost:9281/emit?count=200"
```
3) Inspect:
```bash
curl http://localhost:9282/configs | jq
curl http://localhost:9283/points | jq
```


---

## Local run (without Docker)
Each project now includes `Properties/launchSettings.json`. Start services in separate terminals:

```bash
# terminal 1
cd src/ShopAPI && dotnet run
# terminal 2
cd src/WalletAPI && dotnet run
# terminal 3
cd src/Aggregator && dotnet run
# terminal 4
cd src/Subscriber && dotnet run
```

> Note: for local run you still need RabbitMQ, MongoDB, Redis, PostgreSQL running locally or in containers.
> The Docker path above remains the easiest "everything up" option.
```

Health (local):
- ShopAPI → http://localhost:5280/
- WalletAPI → http://localhost:5281/
- Aggregator → http://localhost:5282/
- Subscriber → http://localhost:5283/
```


## Migrations
- A runtime migration is included under `src/Subscriber/Migrations` (InitialCreate).
- On startup, the Subscriber calls `Database.Migrate()` to apply pending migrations automatically.
- The migration uses the environment variable `SubscriberStore:TableName` to create the table name without hardcoding.


Open **EventAggregation.sln** to work with all services in one solution.
