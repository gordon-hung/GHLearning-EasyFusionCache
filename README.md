# ghlearning-fusioncache-sample

[![.NET](https://github.com/gordon-hung/ghlearning-fusioncache-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-fusioncache-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-fusioncache-sample) [![codecov](https://codecov.io/github/gordon-hung/ghlearning-fusioncache-sample/graph/badge.svg?token=D12HRpI8Yu)](https://codecov.io/github/gordon-hung/ghlearning-fusioncache-sample)

**English** | [繁體中文](README.zh-TW.md)

FusionCacheSample is a sample project that shows how to integrate [FusionCache](https://github.com/ZiggyCreatures/FusionCache) in **.NET 11** to speed up data access and make the system more resilient.

The sample is an announcement API (create, query, publish, archive, delete) backed by MongoDB. Reads go through FusionCache with a Redis distributed cache and Redis backplane, so multiple instances stay consistent.

## Features

* Simpler cache operations
* Fail-safe mechanism
* Configurable expiration (absolute / sliding)
* Distributed L2 cache and backplane on Redis

## Tech stack

- .NET 11 / ASP.NET Core Web API, OpenAPI + Scalar
- FusionCache (`ZiggyCreatures.FusionCache`) + Redis backplane + System.Text.Json serializer
- MongoDB (`MongoDB.Driver`), MediatR 12, MassTransit 8 (RabbitMQ)
- OpenTelemetry, Serilog (Seq), Sentry, health checks for MongoDB and Redis
- xUnit + NSubstitute

## Project structure

| Project | Responsibility |
|---|---|
| `GHLearning.FusionCacheSample.Domain` | Announcement aggregate and repository interfaces |
| `GHLearning.FusionCacheSample.Application` | MediatR commands and queries |
| `GHLearning.FusionCacheSample.Infrastructure` | MongoDB repository, FusionCache and Redis setup, messaging |
| `GHLearning.FusionCacheSample.SharedKernel` | Shared building blocks |
| `GHLearning.FusionCacheSample.WebApi` | `AnnouncementsController`, `Program.cs`, `Dockerfile` |
| `tests/*` | Application and Web API tests. No MongoDB, Redis or RabbitMQ server is needed. |

## Example

```csharp
var cache = new FusionCache(new FusionCacheOptions());

// Set a value
await cache.SetAsync("user:1", new User { Id = 1, Name = "Gordon" }, TimeSpan.FromMinutes(5));

// Load from the data source automatically when the key is missing
var user = await cache.GetOrSetAsync(
    "user:1",
    async _ => await userService.GetUserAsync(1),
    TimeSpan.FromMinutes(5)
);
```

## Getting started

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download), MongoDB, Redis and RabbitMQ (for example from [ghlearning-easydocker](https://github.com/gordon-hung/ghlearning-easydocker)). Connection strings are in `appsettings.json`.

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/GHLearning.FusionCacheSample.WebApi
```

Endpoints live under `/api/Announcements`.

## When to use it

* Speeding up API responses
* Caching frequently queried data
* Fault tolerance in high-traffic systems

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
