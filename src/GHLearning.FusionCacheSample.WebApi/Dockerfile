# 請參閱 https://aka.ms/customizecontainer 了解如何自訂您的偵錯容器，以及 Visual Studio 如何使用此 Dockerfile 來組建您的映像，以加快偵錯速度。

# 此階段用於以快速模式從 VS 執行時 (偵錯設定的預設值)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# 此階段是用來組建服務專案
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Build.props", "."]
COPY ["src/GHLearning.FusionCacheSample.WebApi/GHLearning.FusionCacheSample.WebApi.csproj", "src/GHLearning.FusionCacheSample.WebApi/"]
COPY ["src/GHLearning.FusionCacheSample.Application/GHLearning.FusionCacheSample.Application.csproj", "src/GHLearning.FusionCacheSample.Application/"]
COPY ["src/GHLearning.FusionCacheSample.Domain/GHLearning.FusionCacheSample.Domain.csproj", "src/GHLearning.FusionCacheSample.Domain/"]
COPY ["src/GHLearning.FusionCacheSample.Infrastructure/GHLearning.FusionCacheSample.Infrastructure.csproj", "src/GHLearning.FusionCacheSample.Infrastructure/"]
COPY ["src/GHLearning.FusionCacheSample.SharedKernel/GHLearning.FusionCacheSample.SharedKernel.csproj", "src/GHLearning.FusionCacheSample.SharedKernel/"]
RUN dotnet restore "./src/GHLearning.FusionCacheSample.WebApi/GHLearning.FusionCacheSample.WebApi.csproj"
COPY . .
WORKDIR "/src/src/GHLearning.FusionCacheSample.WebApi"
RUN dotnet build "./GHLearning.FusionCacheSample.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/build

# 此階段可用來發佈要複製到最終階段的服務專案
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./GHLearning.FusionCacheSample.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# 此階段用於生產環境，或以一般模式從 VS 執行時 (未使用偵錯設定時的預設值)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GHLearning.FusionCacheSample.WebApi.dll"]