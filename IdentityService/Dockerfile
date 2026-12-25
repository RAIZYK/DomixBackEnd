FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER app
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["IdentityService/IdentityService.csproj", "IdentityService/"]
COPY ["Domix.Contracts/Domix.Contracts.csproj", "Domix.Contracts/"]

RUN dotnet restore "IdentityService/IdentityService.csproj"

COPY . .

WORKDIR /src/IdentityService

RUN dotnet publish "IdentityService.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "IdentityService.dll"]