# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["FundraisingService.csproj", "services/fundraising-service/"]
RUN dotnet restore "services/fundraising-service/FundraisingService.csproj"

COPY . "services/fundraising-service/"
WORKDIR "/src/services/fundraising-service"
RUN dotnet publish "FundraisingService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN adduser --disabled-password --gecos "" appuser && chown -R appuser:appuser /app
USER appuser

COPY --from=build --chown=appuser:appuser /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "FundraisingService.dll"]
