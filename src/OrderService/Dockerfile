# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY nuget.config ./
COPY EcommerceMicroservices.sln ./
COPY src/CommerceHub.Contracts/CommerceHub.Contracts.csproj src/CommerceHub.Contracts/
COPY src/CommerceHub.AspNetCore/CommerceHub.AspNetCore.csproj src/CommerceHub.AspNetCore/
COPY src/CommerceHub.Messaging/CommerceHub.Messaging.csproj src/CommerceHub.Messaging/
COPY src/OrderService/OrderService.csproj src/OrderService/

RUN dotnet restore src/OrderService/OrderService.csproj

COPY src/CommerceHub.Contracts/ src/CommerceHub.Contracts/
COPY src/CommerceHub.AspNetCore/ src/CommerceHub.AspNetCore/
COPY src/CommerceHub.Messaging/ src/CommerceHub.Messaging/
COPY src/OrderService/ src/OrderService/

RUN dotnet publish src/OrderService/OrderService.csproj -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

USER $APP_UID
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OrderService.dll"]