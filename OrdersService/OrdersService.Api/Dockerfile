# ── Stage 1: build ───────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY OrdersService.Api/OrdersService.Api.csproj                 OrdersService.Api/
COPY OrdersService.Application/OrdersService.Application.csproj OrdersService.Application/
COPY OrdersService.Infrastructure/OrdersService.Infrastructure.csproj OrdersService.Infrastructure/
COPY OrdersService.Domain/OrdersService.Domain.csproj           OrdersService.Domain/

RUN dotnet restore OrdersService.Api/OrdersService.Api.csproj

COPY . .
RUN dotnet publish OrdersService.Api/OrdersService.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ── Stage 2: runtime ─────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "OrdersService.Api.dll"]