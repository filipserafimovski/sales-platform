# -------- BUILD STAGE --------
# Use the full .NET SDK image to build & restore packages
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Set working directory inside the container
WORKDIR /src

# Copy only solution & project files first
# This leverages Docker layer caching for dependencies
COPY SalesPlatform/SalesPlatform.slnx SalesPlatform/
COPY SalesPlatform/src/SalesPlatform.Domain/SalesPlatform.Domain.csproj SalesPlatform/src/SalesPlatform.Domain/
COPY SalesPlatform/src/SalesPlatform.Application/SalesPlatform.Application.csproj SalesPlatform/src/SalesPlatform.Application/
COPY SalesPlatform/src/SalesPlatform.Infrastructure/SalesPlatform.Infrastructure.csproj SalesPlatform/src/SalesPlatform.Infrastructure/
COPY SalesPlatform/src/SalesPlatform.Worker/SalesPlatform.Worker.csproj SalesPlatform/src/SalesPlatform.Worker/
COPY SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/SalesPlatform.Tools.DatabaseMigrator.csproj SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/
COPY SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/SalesPlatform.Tools.DataSeeder.csproj SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/

# Restore NuGet packages for Worker project only
RUN dotnet restore SalesPlatform/src/SalesPlatform.Worker/SalesPlatform.Worker.csproj

# Copy all source code into the container
COPY SalesPlatform/ SalesPlatform/

# Publish the Worker service and the one-shot provisioning tools
RUN dotnet publish /src/SalesPlatform/src/SalesPlatform.Worker/SalesPlatform.Worker.csproj -c Release -o /app/publish
RUN dotnet publish /src/SalesPlatform/tools/SalesPlatform.Tools.DatabaseMigrator/SalesPlatform.Tools.DatabaseMigrator.csproj -c Release -o /app/tools/SalesPlatform.Tools.DatabaseMigrator
RUN dotnet publish /src/SalesPlatform/tools/SalesPlatform.Tools.DataSeeder/SalesPlatform.Tools.DataSeeder.csproj -c Release -o /app/tools/SalesPlatform.Tools.DataSeeder

# -------- RUNTIME STAGE --------
# Use lightweight .NET runtime image (no SDK, smaller)
FROM mcr.microsoft.com/dotnet/aspnet:10.0

# Set working directory for runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Copy published output from build stage
COPY --from=build /app/publish .
COPY --from=build /app/tools ./tools

# Set entrypoint to run the Worker service
ENTRYPOINT ["dotnet", "SalesPlatform.Worker.dll"]
