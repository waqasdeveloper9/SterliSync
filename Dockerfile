FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props EbayAutomation.slnx ./
COPY src/Core/Core.Domain/Core.Domain.csproj src/Core/Core.Domain/
COPY src/Core/Core.Contracts/Core.Contracts.csproj src/Core/Core.Contracts/
COPY src/Infrastructure/Infrastructure.Persistence/Infrastructure.Persistence.csproj src/Infrastructure/Infrastructure.Persistence/
COPY src/Host/Host.WebApp/Host.WebApp.csproj src/Host/Host.WebApp/
RUN dotnet restore src/Host/Host.WebApp/Host.WebApp.csproj

COPY src/ src/
RUN dotnet publish src/Host/Host.WebApp/Host.WebApp.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Host.WebApp.dll"]
