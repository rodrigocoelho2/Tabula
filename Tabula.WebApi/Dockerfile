# Tabula.WebApi — accounts, the shelf, plays and stats, the sleeves and the rules assistant (Gemini). Not published on any port: only the website reaches it.
# Build context: the solution folder.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Tabula.Library/Tabula.Library.csproj Tabula.Library/
COPY Tabula.WebApi/Tabula.WebApi.csproj Tabula.WebApi/
RUN dotnet restore Tabula.WebApi/Tabula.WebApi.csproj
COPY Tabula.Library/ Tabula.Library/
COPY Tabula.WebApi/ Tabula.WebApi/
# Files copied from a NAS share can keep owner-only permissions; the app runs as the non-root "app" user.
RUN dotnet publish Tabula.WebApi/Tabula.WebApi.csproj -c Release -o /app --no-restore \
    && chmod -R a+rX /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    TZ=Europe/Lisbon

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Tabula.WebApi.dll"]
