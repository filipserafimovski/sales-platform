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

# Restore NuGet packages for Worker project only
RUN dotnet restore SalesPlatform/src/SalesPlatform.Worker/SalesPlatform.Worker.csproj

# Copy all source code into the container
COPY SalesPlatform/ SalesPlatform/

# Set working directory to Worker project
WORKDIR /src/SalesPlatform/src/SalesPlatform.Worker

# Publish the Worker project (produces optimized, self-contained output)
# -c Release = Release configuration
# -o /app/publish = output folder
RUN dotnet publish -c Release -o /app/publish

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

# Set entrypoint to run the Worker service
ENTRYPOINT ["dotnet", "SalesPlatform.Worker.dll"]
