# -------- build stage --------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# copy entire solution
COPY SalesPlatform/ .

# restore
RUN dotnet restore tools/SalesPlatform.Tools.DatabaseMigrator/SalesPlatform.Tools.DatabaseMigrator.csproj

# publish (no runtime build later)
RUN dotnet publish tools/SalesPlatform.Tools.DatabaseMigrator/SalesPlatform.Tools.DatabaseMigrator.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false


# -------- runtime stage --------
FROM mcr.microsoft.com/dotnet/runtime:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "SalesPlatform.Tools.DatabaseMigrator.dll"]
