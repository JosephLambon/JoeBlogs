# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for layer caching
COPY JoeBlogs.slnx .
COPY src/JoeBlogs.Core/JoeBlogs.Core.csproj src/JoeBlogs.Core/
COPY src/JoeBlogs.Infrastructure/JoeBlogs.Infrastructure.csproj src/JoeBlogs.Infrastructure/
COPY src/JoeBlogs.Web/JoeBlogs.Web.csproj src/JoeBlogs.Web/

# Restore dependencies
RUN dotnet restore JoeBlogs.slnx --runtime linux-x64

# Copy all source code
COPY src/ src/

# Build and publish
RUN dotnet publish src/JoeBlogs.Web/JoeBlogs.Web.csproj \
    --configuration Release \
    --runtime linux-x64 \
    --no-self-contained \
    --output /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "JoeBlogs.Web.dll"]
