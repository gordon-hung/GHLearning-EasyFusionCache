# ghlearning-fusioncache-sample

[![.NET](https://github.com/gordon-hung/ghlearning-fusioncache-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-fusioncache-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-fusioncache-sample) [![codecov](https://codecov.io/github/gordon-hung/ghlearning-fusioncache-sample/graph/badge.svg?token=D12HRpI8Yu)](https://codecov.io/github/gordon-hung/ghlearning-fusioncache-sample)

[English](README.md) | **繁體中文**

FusionCacheSample 是一個示範專案，展示如何在 **.NET 11** 中整合 [FusionCache](https://github.com/ZiggyCreatures/FusionCache)，用來提升資料存取效能並強化系統穩定性。

範例是以 MongoDB 為儲存的公告 API（建立、查詢、發布、歸檔、刪除）。讀取經過 FusionCache，並以 Redis 作為分散式快取與 backplane，讓多個執行個體保持一致。

## 特色

* 簡化快取操作
* 支援 Fail-Safe 機制
* 可設定到期策略（絕對／滑動）
* 以 Redis 作為 L2 分散式快取與 backplane

## 技術堆疊

- .NET 11 / ASP.NET Core Web API，OpenAPI + Scalar
- FusionCache（`ZiggyCreatures.FusionCache`）+ Redis backplane + System.Text.Json 序列化
- MongoDB（`MongoDB.Driver`）、MediatR 12、MassTransit 8（RabbitMQ）
- OpenTelemetry、Serilog（Seq）、Sentry，MongoDB 與 Redis 健康檢查
- xUnit + NSubstitute

## 專案結構

| 專案 | 職責 |
|---|---|
| `GHLearning.FusionCacheSample.Domain` | 公告聚合與 Repository 介面 |
| `GHLearning.FusionCacheSample.Application` | MediatR command 與 query |
| `GHLearning.FusionCacheSample.Infrastructure` | MongoDB Repository、FusionCache 與 Redis 設定、訊息傳遞 |
| `GHLearning.FusionCacheSample.SharedKernel` | 共用元件 |
| `GHLearning.FusionCacheSample.WebApi` | `AnnouncementsController`、`Program.cs`、`Dockerfile` |
| `tests/*` | 應用層與 Web API 測試，不需要 MongoDB、Redis 或 RabbitMQ 伺服器。 |

## 範例程式碼

```csharp
var cache = new FusionCache(new FusionCacheOptions());

// 設定快取
await cache.SetAsync("user:1", new User { Id = 1, Name = "Gordon" }, TimeSpan.FromMinutes(5));

// 快取不存在時自動從資料來源取得
var user = await cache.GetOrSetAsync(
    "user:1",
    async _ => await userService.GetUserAsync(1),
    TimeSpan.FromMinutes(5)
);
```

## 快速開始

需求：[.NET 11 SDK](https://dotnet.microsoft.com/download)、MongoDB、Redis 與 RabbitMQ（例如使用 [ghlearning-easydocker](https://github.com/gordon-hung/ghlearning-easydocker)）。連線字串位於 `appsettings.json`。

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/GHLearning.FusionCacheSample.WebApi
```

端點位於 `/api/Announcements`。

## 適用場景

* API 回應加速
* 頻繁查詢的資料快取
* 高流量系統容錯設計

## 給 AI agent

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
