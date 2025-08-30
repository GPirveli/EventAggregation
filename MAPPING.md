# Requirement ↔ Implementation Map (concise)

1) Two client services produce multiple event types and can create aggregation configs
   - src/ShopAPI/Program.cs  (Minimal API endpoints /emit, /config, /sample-config; options-driven)
   - src/WalletAPI/Program.cs (same)
2) Events include eventType, customerId, amount (+ extras)
   - src/Shared/Contracts.cs → EventMessage
3) Aggregation service consumes events+configs, applies filters and emits points using Redis thresholding
   - src/Aggregator/Program.cs (RabbitMQ consumers, Mongo for configs, Redis Lua for atomic threshold)
4) Subscriber service persists aggregated points and exposes a query endpoint
   - src/Subscriber/Data/*.cs (EF Core DbContext & entity)
   - src/Subscriber/Program.cs (/points LINQ aggregate)
5) Zero hardcodes (all config via IOptions<T>)
   - src/Shared/Options.cs (RabbitMqOptions, MongoOptions, RedisOptions, ProducerOptions, SampleConfigOptions, SubscriberStoreOptions)
   - appsettings.json + docker-compose env override for each service
6) Tech stack via Docker Compose
   - docker-compose.yml (RabbitMQ, MongoDB, Redis, PostgreSQL + 4 services)
