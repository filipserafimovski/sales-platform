# -------- build stage --------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# copy entire solution
COPY SalesPlatform/ .

# restore
RUN dotnet restore tools/Tools.DataSeeder/Tools.DataSeeder.csproj

# publish (no runtime build later)
RUN dotnet publish tools/Tools.DataSeeder/Tools.DataSeeder.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false


# -------- runtime stage --------
FROM mcr.microsoft.com/dotnet/runtime:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Tools.DataSeeder.dll"]

