# Stage 1: Build & Publish (.NET 10 SDK)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY BiSweat.csproj ./
RUN dotnet restore BiSweat.csproj

COPY . ./
RUN dotnet publish BiSweat.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime (.NET 10 ASP.NET)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Persistent SQLite volume mount directory (Railway / Fly.io Volume -> /app/data)
RUN mkdir -p /app/data /app/wwwroot/images/custom

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
ENV DATA_DIR=/app/data

EXPOSE 8080

ENTRYPOINT ["dotnet", "BiSweat.dll"]
