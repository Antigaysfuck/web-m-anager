# Сборка и публикация
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY ["src/WarehouseManager.Api/WarehouseManager.Api.csproj", "src/WarehouseManager.Api/"]
COPY ["src/WarehouseManager.Core/WarehouseManager.Core.csproj", "src/WarehouseManager.Core/"]
COPY ["src/WarehouseManager.Infrastructure/WarehouseManager.Infrastructure.csproj", "src/WarehouseManager.Infrastructure/"]
RUN dotnet restore "src/WarehouseManager.Api/WarehouseManager.Api.csproj"

COPY . .
RUN dotnet publish "src/WarehouseManager.Api/WarehouseManager.Api.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false

# Запуск
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WarehouseManager.Api.dll"]
