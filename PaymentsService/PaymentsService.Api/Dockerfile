# ---------- Stage 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала csproj — кеш restore между сборками
COPY PaymentsService.Api/PaymentsService.Api.csproj                     PaymentsService.Api/
COPY PaymentsService.Application/PaymentsService.Application.csproj     PaymentsService.Application/
COPY PaymentsService.Domain/PaymentsService.Domain.csproj               PaymentsService.Domain/
COPY PaymentsService.Infrastructure/PaymentsService.Infrastructure.csproj PaymentsService.Infrastructure/

RUN dotnet restore "PaymentsService.Api/PaymentsService.Api.csproj"

COPY . .
WORKDIR /src/PaymentsService.Api
RUN dotnet publish "PaymentsService.Api.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false

# ---------- Stage 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PaymentsService.Api.dll"]