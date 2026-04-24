FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json nuget.config ./
COPY ClaudeConnector.McpGateway.sln ./
COPY src/ ./src/

RUN dotnet restore ClaudeConnector.McpGateway.sln --nologo
RUN dotnet publish src/ClaudeConnector.McpGateway.Host/ClaudeConnector.McpGateway.Host.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN addgroup --gid 1654 appgroup && adduser --uid 1654 --gid 1654 --disabled-password --gecos "" appuser

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish ./

USER 1654

ENTRYPOINT ["dotnet", "ClaudeConnector.McpGateway.Host.dll"]
