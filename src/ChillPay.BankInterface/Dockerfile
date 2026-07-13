# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/ChillPay.BankInterface/ChillPay.BankInterface.csproj", "src/ChillPay.BankInterface/"]
RUN dotnet restore "src/ChillPay.BankInterface/ChillPay.BankInterface.csproj" -p:IncludeTests=false

# IncludeTests=false กัน test code/test framework ไม่ให้ติดไปกับ production image
COPY src/ChillPay.BankInterface/ src/ChillPay.BankInterface/
RUN dotnet publish "src/ChillPay.BankInterface/ChillPay.BankInterface.csproj" -c Release -o /app --no-restore -p:IncludeTests=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ChillPay.BankInterface.dll"]
