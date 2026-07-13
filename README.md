# ChillPay

Payment system แบ่งเป็น 4 service ตาม bounded context:

| Service | หน้าที่ |
|---|---|
| **ChillPay.Internal** | เตรียมข้อมูล + ส่งรายการไปสร้างที่ธนาคารปลายทาง |
| **ChillPay.BankInterface** | รับ webhook ผลการชำระเงินจากธนาคาร |
| **ChillPay.Worker** | polling เช็คสถานะรายการจากธนาคาร (fallback เผื่อ webhook หลุด) |
| **ChillPay.Content** | เว็บแสดงข้อมูล (อ่านผ่าน HTTP ไปที่ Internal เท่านั้น) |

**Internal, BankInterface, Worker แต่ละตัวเป็น 1 project เดียว** — รวม Entity, Service, DTO,
DbContext, Repository เข้าไปในโปรเจกต์ของ service นั้นเองแล้ว (ไม่มี `*.Core`/`*.Infrastructure`
แยกอีกต่อไป) แต่ละ service มีสำเนาของตัวเองแยกขาดจากกันโดยสิ้นเชิง (ไม่ share กันข้าม service)
แม้ทั้ง 3 ตัวจะแก้ไข `Transaction` แถวเดียวกันในตาราง `transactions` เดียวกันของ **SQL Server
ที่ deploy อยู่ภายนอก** (ไม่ใช่ container ในเครื่อง — ดูหัวข้อ "รันโลคอลด้วย Docker Compose"
ด้านล่าง) ก็ตาม การตัดสินใจนี้แลก:
- **ข้อดี:** deploy blast radius เล็กลง (แก้ business logic ของ service ไหนกระทบแค่ service นั้น),
  จำนวนโปรเจกต์ในทั้ง solution ลดจาก 17 เหลือ **4 project** (ไม่มี test project แยกแล้วด้วย —
  test code ย้ายเข้าไปอยู่ใน `Tests/` ของแต่ละ service project เอง) จัดการง่ายขึ้นมาก
- **ข้อเสีย:** ไม่มี boundary ทางกายภาพกัน business logic (`Transaction.cs`, `TransactionService.cs`)
  ไม่ให้ปนกับ EF Core/persistence logic อีกต่อไป (เดิมกฎนี้บังคับด้วย ProjectReference) ต้องอาศัย
  วินัยตอนเขียนโค้ดแทน และยังมีความเสี่ยงเดิมที่ retry/concurrency logic ของแต่ละ service **drift
  ไม่ตรงกัน** ในระยะยาว — ถ้าจะแก้ status-transition rule หรือ concurrency logic ต้องแก้ให้ครบ
  ทั้ง 3 service ด้วยมือทุกครั้ง

Content ไม่ reference โค้ดของ service ไหนเลย — เป็น read-only consumer ที่คุยผ่าน REST API
เท่านั้น เพื่อให้แยกขาดจากอีก 3 service จริง ๆ ทั้งเรื่อง deploy และเรื่อง schema

## โครงสร้าง

```
src/
├── ChillPay.Internal/       Deploy #1 — Entity/Service/DbContext/Repository/Controller/Tests รวมกันหมด
├── ChillPay.BankInterface/  Deploy #2 — เช่นเดียวกัน (webhook)
├── ChillPay.Worker/         Deploy #3 — เช่นเดียวกัน (background polling)
└── ChillPay.Content/        Deploy #4 — ไม่ reference โค้ดของ service ไหนเลย
```

แต่ละ service project มี `Tests/` folder ของตัวเองอยู่ข้างใน (เช่น
`src/ChillPay.Internal/Tests/`) แทนที่จะเป็น test project แยกต่างหาก — ควบคุมด้วย MSBuild
property `IncludeTests` (default `true`): `dotnet build`/`dotnet test` ปกติจะ compile test
code + xunit/Moq เข้ามาด้วย แต่ `Dockerfile` ตอน publish ส่ง `-p:IncludeTests=false` เพื่อไม่ให้
test code/test framework ติดไปกับ production image (ตรวจแล้วว่า publish output ไม่มี
xunit/Moq/testhost dll หลุดไปเลย)

**ข้อควรระวัง:** ทั้ง 3 service ชี้ไปตาราง `transactions` เดียวกันในฐานข้อมูลเดียวกัน —
**ฐานข้อมูล/schema มีอยู่แล้วจากภายนอก จัดการโดยทีมอื่น ไม่ได้ใช้ EF Core Migrations ในการสร้าง/แก้
schema จากฝั่งแอปเลย** (ไม่มี `Migrations/` folder, ไม่มี `Microsoft.EntityFrameworkCore.Design`
ติดตั้งไว้) — `TransactionConfiguration.cs` ในแต่ละ service (`Persistence/Configurations/`)
แค่ระบุว่า EF Core ควรแมป entity เข้ากับ column/table ที่มีอยู่แล้วยังไงเท่านั้น ถ้า schema จริง
เปลี่ยน ต้องแก้ `TransactionConfiguration.cs` ให้ตรงกับของจริงด้วยมือทั้ง 3 service (ไม่ใช่สร้าง
migration)

## รันโลคอลด้วย Docker Compose

**DB เป็น SQL Server ภายนอกที่มีอยู่แล้ว ไม่ได้รันเป็น container ใน compose นี้ และแอปไม่ได้
สร้าง/migrate schema เอง** — ต้องตั้งค่า `ConnectionStrings__DefaultConnection` ของทั้ง 3
service (Internal, BankInterface, Worker) ให้ชี้ไปที่ SQL Server จริงที่มี schema พร้อมอยู่แล้ว
ก่อน `docker compose up` ถึงจะใช้งานได้ (ค่าปัจจุบันใน `docker-compose.yml`/`appsettings.json`
เป็น placeholder `sqlserver-external.example.com` ยังต่อจริงไม่ได้)

```bash
docker compose up --build
```

- Internal: http://localhost:5001/swagger
- BankInterface: http://localhost:5002/swagger
- Content: http://localhost:5003/swagger
- Worker: ไม่มี HTTP endpoint (background service อย่างเดียว) ดู log ด้วย `docker compose logs -f chillpay-worker`

## GitLab CI/CD

`.gitlab-ci.yml` ใช้ **path-based rules** — แก้โค้ดของ service ไหน ก็ build/deploy เฉพาะ service
นั้น ไม่กระทบ service อื่นเลย (แต่ละ service เป็น 1 project อิสระตั้งแต่แยก Core/Infrastructure
ออก — ดูหัวข้อ "โครงสร้าง" ด้านบนเรื่อง tradeoff ที่แลกมา)

**สิ่งที่ต้องตั้งค่าก่อนใช้งานจริง:**

1. **GitLab Container Registry** ต้องเปิดใช้งาน (ปกติเปิดอยู่แล้ว ใช้ `$CI_REGISTRY_IMAGE` อัตโนมัติ)
2. **Kubernetes access** — pipeline ใช้ `kubectl` ต้องมี:
   - GitLab Kubernetes Agent เชื่อมต่อไว้ (แนะนำ) หรือ
   - ตั้ง `KUBECONFIG` เป็น CI/CD variable (Settings → CI/CD → Variables, type: File)
3. **Namespace/Deployment ชื่อ** ในสคริปต์อ้างอิง `chillpay-internal`, `chillpay-content`,
   `chillpay-bankinterface`, `chillpay-worker` ใน namespace `chillpay` — แก้ชื่อให้ตรงกับ
   K8s manifest จริงของคุณ ถ้าใช้ชื่ออื่น
4. ถ้ายังไม่มี K8s ใช้ deploy ผ่าน `docker compose` หรือ SSH เข้า server แทนได้ — แค่แก้ script
   ใน `deploy-*` job แต่ละตัว โครง path-based rules ยังใช้แนวคิดเดิมได้

## Environment (DEV / SIT / SANDBOX / PROD)

แต่ละ service (Internal, BankInterface, Worker, Content) มี `appsettings.{ENV}.json` แยกตาม
environment อยู่แล้ว — เลือกด้วยตัวแปร `ASPNETCORE_ENVIRONMENT`:

| ASPNETCORE_ENVIRONMENT | ไฟล์ที่โหลดทับ `appsettings.json` |
|---|---|
| `Development` (คือ DEV) | `appsettings.Development.json` |
| `SIT` | `appsettings.SIT.json` |
| `SANDBOX` | `appsettings.SANDBOX.json` |
| `PROD` | `appsettings.PROD.json` |

**DEV ใช้ชื่อมาตรฐานของ ASP.NET Core คือ `Development`** (ไม่ใช่ `DEV`) เพราะเป็นชื่อ
environment ที่ ASP.NET Core รู้จักเป็น built-in อยู่แล้ว (`IsDevelopment()`,
`app.UseDeveloperExceptionPage()` ฯลฯ ผูกกับชื่อนี้โดยตรง) — `docker-compose.yml` (รัน local)
ตั้ง `ASPNETCORE_ENVIRONMENT: "Development"` อยู่แล้วเดิม จึงโหลด `appsettings.Development.json`
นี้ให้อัตโนมัติทันทีโดยไม่ต้องแก้อะไรเพิ่ม ส่วน SIT/SANDBOX/PROD เป็นชื่อ custom ที่ตั้งเองตาม
convention ทั่วไปของ ASP.NET Core ที่รองรับชื่อ environment อะไรก็ได้

**ค่าทั้งหมดในไฟล์เหล่านี้ยังเป็น placeholder** (`sqlserver-dev.example.com`,
`bank-dev.example.com`, password `changeme` ฯลฯ) ต้องแทนที่ด้วยค่าจริงต่อ environment ก่อน
deploy จริง — ปกติควรตั้งผ่าน environment variable / secret manager ตอน deploy (เช่น ECS Task
Definition environment/secrets) ไม่ใช่แก้ค่าจริงลงในไฟล์ JSON ที่ commit เข้า repo

**ข้อควรระวัง (case-sensitive):** Docker image รันบน Linux — ชื่อไฟล์ `appsettings.SIT.json`
ต้องตรงตัวพิมพ์ใหญ่-เล็กกับค่า `ASPNETCORE_ENVIRONMENT` เป๊ะๆ (`SIT`/`SANDBOX`/`PROD` ไม่ใช่
`sit`/`Sit` ฯลฯ, ส่วน DEV คือ `Development` ตัว D ใหญ่ตัวเดียวตาม ASP.NET Core convention)
ไม่งั้นจะ fallback ไปใช้แค่ `appsettings.json` เฉยๆ โดยไม่มี error เตือน

`.gitlab-ci.yml` ตอนนี้ยัง deploy ไป environment เดียว (`production/*`) — ยังไม่ได้แตกเป็น
job แยกต่อ DEV/SIT/SANDBOX/PROD (ต้องคุยเรื่อง branch/trigger strategy ก่อนถ้าต้องการให้ CI
เลือก environment อัตโนมัติ)

### ECS Task Definitions

`deploy/ecs/task-definitions/` มี ECS task definition (`.json`, format ตรงกับ
`aws ecs register-task-definition --cli-input-json file://...`) แยกไฟล์ต่อ **service × environment**
(4 service × 4 environment = 16 ไฟล์ เช่น `internal-dev.json`, `internal-sit.json`,
`internal-sandbox.json`, `internal-prod.json`, ...) แต่ละไฟล์ตั้ง
`containerDefinitions[].environment` ให้มี `ASPNETCORE_ENVIRONMENT` ตรงกับ environment ของไฟล์
นั้น (ใช้ค่าเดียวกับตารางด้านบน: `Development`/`SIT`/`SANDBOX`/`PROD`) เพื่อให้ container เลือก
โหลด `appsettings.{ENV}.json` ที่ bake เข้า image ไว้แล้วถูกไฟล์ — **ไม่ได้ซ้ำใส่
ConnectionStrings/BankGateway ฯลฯ เป็น environment variable ในนี้อีก** เพราะ appsettings ที่ bake
มากับ image จัดการให้แล้ว

**ยังเป็นโครงตั้งต้น มี placeholder ที่ต้องแทนค่าจริงก่อนใช้งาน:**
- `<ACCOUNT_ID>`, `<REGION>` — AWS account ID และ region จริง (ทุกไฟล์)
- `executionRoleArn`/`taskRoleArn` — ต้องสร้าง IAM role จริงก่อน (ตอนนี้เป็นชื่อ placeholder
  `chillpay-ecs-execution-role` / `chillpay-ecs-task-role`)
- `cpu`/`memory` — ใส่ค่ากลางๆ ไว้ก่อน (`256`/`512` สำหรับ DEV/SIT/SANDBOX, `512`/`1024` สำหรับ
  PROD) ควรปรับตามโหลดจริงทีหลัง
- `worker-*.json` ไม่มี `portMappings` (ตรงกับ Dockerfile — ไม่มี HTTP endpoint)
- Secrets (connection string password, bank API key) **ยังไม่ได้ผูกกับ AWS Secrets
  Manager/SSM Parameter Store ในนี้** — ตอนนี้พึ่งพา placeholder ใน `appsettings.*.json` ที่ bake
  เข้า image (ดู checklist ด้านล่าง เรื่องย้าย secret ออกจาก image)
- ยังไม่มี ECS cluster/service (`aws ecs create-service` หรือ Terraform/CloudFormation ที่สร้าง
  service ผูกกับ task definition พวกนี้) และ `.gitlab-ci.yml` ยังไม่ได้เรียกใช้ไฟล์พวกนี้ (ยังเป็น
  `kubectl` อยู่ — ดูหัวข้อ GitLab CI/CD ด้านบน)

## Checklist ก่อน deploy จริง

- [ ] ใส่ HMAC/signature verification ใน `BankWebhookController.ReceivePaymentResult`
      (ตอนนี้มีแค่ TODO comment ไว้ — **ห้าม deploy production โดยไม่ verify** เพราะ endpoint
      นี้เปิดรับ public และแก้ status transaction ได้)
- [ ] แทนค่า placeholder ใน `appsettings.{DEV,SIT,SANDBOX,PROD}.json` ทุก service ด้วยค่าจริง
      (SQL Server host, bank endpoint) และตรวจว่า `TransactionConfiguration.cs` ทั้ง 3 service
      แมป column ตรงกับ schema จริงของตาราง `transactions` ที่มีอยู่แล้ว (แอปไม่ migrate เอง)
- [ ] เปลี่ยน connection string / secrets ทั้งหมดออกจาก `appsettings.*.json` ไปเป็น environment
      variable หรือ secret manager จริง (ตอนนี้ใส่ placeholder `changeme` ไว้ในทุก environment)
- [ ] ตั้ง `BankGateway:BaseUrl` / `ExternalNotify:BaseUrl` / `InternalApi:BaseUrl` ให้ชี้
      endpoint จริงต่อ environment (ตอนนี้เป็น placeholder ทั้งหมด)
- [ ] เพิ่ม health check / readiness probe ให้ K8s manifest (endpoint `/health` มีให้แล้วใน
      Internal, BankInterface, Content)
- [ ] พิจารณาทำ dead-letter/alert ถ้า transaction ค้าง `Pending` นานเกินไป (Worker ควร log
      warning หรือแจ้งเตือนแยกสำหรับเคสนี้)
