# -------- BUILD STAGE --------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# copy solution
COPY SalesPlatform/SalesPlatform.slnx SalesPlatform/

# copy project files individually to leverage Docker layer caching
COPY SalesPlatform/src/SalesPlatform.Domain/SalesPlatform.Domain.csproj SalesPlatform/src/SalesPlatform.Domain/
COPY SalesPlatform/src/SalesPlatform.Application/SalesPlatform.Application.csproj SalesPlatform/src/SalesPlatform.Application/
COPY SalesPlatform/src/SalesPlatform.Infrastructure/SalesPlatform.Infrastructure.csproj SalesPlatform/src/SalesPlatform.Infrastructure/
COPY SalesPlatform/src/SalesPlatform.API/SalesPlatform.API.csproj SalesPlatform/src/SalesPlatform.API/

# restore dependencies
RUN dotnet restore SalesPlatform/src/SalesPlatform.API/SalesPlatform.API.csproj

# copy all source
COPY SalesPlatform/ SalesPlatform/

WORKDIR /src/SalesPlatform/src/SalesPlatform.API
RUN dotnet publish -c Release -o /app/publish

# -------- RUNTIME STAGE --------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "SalesPlatform.API.dll"]
