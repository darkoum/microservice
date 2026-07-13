# syntax=docker/dockerfile:1
# หมายเหตุ: Content ไม่ reference โค้ดของ service ไหนเลย (คุยผ่าน REST API ไปที่ Internal
# เท่านั้น) — copy เฉพาะ src/ChillPay.Content/ ของตัวเอง image เล็กและ build เร็วกว่า 3 service อื่น
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/ChillPay.Content/ChillPay.Content.csproj", "src/ChillPay.Content/"]
RUN dotnet restore "src/ChillPay.Content/ChillPay.Content.csproj" -p:IncludeTests=false

# IncludeTests=false กัน test code/test framework ไม่ให้ติดไปกับ production image
COPY src/ChillPay.Content/ src/ChillPay.Content/
RUN dotnet publish "src/ChillPay.Content/ChillPay.Content.csproj" -c Release -o /app --no-restore -p:IncludeTests=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ChillPay.Content.dll"]
