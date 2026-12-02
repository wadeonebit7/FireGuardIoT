FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY FireGuardIoT.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
RUN adduser --disabled-password --home /app --gecos "" fireguard \
    && mkdir -p /app/.aspnet/DataProtection-Keys \
    && chown -R fireguard:fireguard /app
COPY --from=build --chown=fireguard:fireguard /app/publish .
USER fireguard
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FireGuardIoT.dll"]
