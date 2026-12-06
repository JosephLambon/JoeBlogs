# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for layer caching
COPY src/JoeBlogs.Domain/JoeBlogs.Domain.csproj src/JoeBlogs.Domain/
COPY src/JoeBlogs.Application/JoeBlogs.Application.csproj src/JoeBlogs.Application/
COPY src/JoeBlogs.Infrastructure/JoeBlogs.Infrastructure.csproj src/JoeBlogs.Infrastructure/
COPY src/JoeBlogs.Web/JoeBlogs.Web.csproj src/JoeBlogs.Web/

# Restore only the Web project (transitively restores Domain, Application + Infrastructure)
RUN dotnet restore src/JoeBlogs.Web/JoeBlogs.Web.csproj --runtime linux-x64

# Copy all source code
COPY src/ src/

# Build and publish
RUN dotnet publish src/JoeBlogs.Web/JoeBlogs.Web.csproj \
    --configuration Release \
    --no-self-contained \
    --output /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# 8080 = HTTP (for HTTPS redirect), 8443 = HTTPS (Kestrel reads cert from /https mount)
EXPOSE 8080
EXPOSE 8443

# Azure Container Apps ingress terminates TLS and forwards to a single HTTP
# port. Bind Kestrel to 8080 so the container listens where ingress expects.
# (docker-compose can still override ASPNETCORE_URLS for the local HTTPS setup.)
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "JoeBlogs.Web.dll"]
