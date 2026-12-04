# API image for Render. Build context: Inventory.System.Backend.
# Configuration comes from environment variables (appsettings files are not versioned, ADR-013).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first, so the restore layer is reused while no dependency changes
COPY Inventory.System.Api/Inventory.System.Api.csproj Inventory.System.Api/
COPY Inventory.System.Application/Inventory.System.Application.csproj Inventory.System.Application/
COPY Inventory.System.Domain/Inventory.System.Domain.csproj Inventory.System.Domain/
COPY Inventory.System.Infrastructure/Inventory.System.Infrastructure.csproj Inventory.System.Infrastructure/
RUN dotnet restore Inventory.System.Api/Inventory.System.Api.csproj

COPY Inventory.System.Api/ Inventory.System.Api/
COPY Inventory.System.Application/ Inventory.System.Application/
COPY Inventory.System.Domain/ Inventory.System.Domain/
COPY Inventory.System.Infrastructure/ Inventory.System.Infrastructure/
RUN dotnet publish Inventory.System.Api/Inventory.System.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Render forwards HTTPS traffic to this port as plain HTTP
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# Non-root user that the .NET images provide
USER $APP_UID
ENTRYPOINT ["dotnet", "Inventory.System.Api.dll"]
