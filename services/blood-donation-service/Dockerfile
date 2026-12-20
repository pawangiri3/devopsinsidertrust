# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["BloodDonationService.csproj", "services/blood-donation-service/"]
RUN dotnet restore "services/blood-donation-service/BloodDonationService.csproj"

COPY . "services/blood-donation-service/"
WORKDIR "/src/services/blood-donation-service"
RUN dotnet publish "BloodDonationService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN adduser --disabled-password --gecos "" appuser && chown -R appuser:appuser /app
USER appuser

COPY --from=build --chown=appuser:appuser /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "BloodDonationService.dll"]