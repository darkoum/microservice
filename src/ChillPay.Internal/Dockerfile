# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# copy เฉพาะ .csproj ก่อนเพื่อ cache layer restore
COPY ["src/ChillPay.Internal/ChillPay.Internal.csproj", "src/ChillPay.Internal/"]
RUN dotnet restore "src/ChillPay.Internal/ChillPay.Internal.csproj" -p:IncludeTests=false

# copy source ที่เหลือแล้ว publish — IncludeTests=false กัน test code/test framework
# (xunit, Moq, Microsoft.NET.Test.Sdk) ไม่ให้ติดไปกับ production image
COPY src/ChillPay.Internal/ src/ChillPay.Internal/
RUN dotnet publish "src/ChillPay.Internal/ChillPay.Internal.csproj" -c Release -o /app --no-restore -p:IncludeTests=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ChillPay.Internal.dll"]
