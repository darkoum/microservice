# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/ChillPay.Worker/ChillPay.Worker.csproj", "src/ChillPay.Worker/"]
RUN dotnet restore "src/ChillPay.Worker/ChillPay.Worker.csproj" -p:IncludeTests=false

# IncludeTests=false กัน test code/test framework ไม่ให้ติดไปกับ production image
COPY src/ChillPay.Worker/ src/ChillPay.Worker/
RUN dotnet publish "src/ChillPay.Worker/ChillPay.Worker.csproj" -c Release -o /app --no-restore -p:IncludeTests=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser
COPY --from=build /app .
ENTRYPOINT ["dotnet", "ChillPay.Worker.dll"]
