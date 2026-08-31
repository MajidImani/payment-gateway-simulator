# راهنمای راه اندازی

## 📋 سریع شروع (Quick Start)

### گزینه 1: Docker Compose (پیشنهادی)

```bash
# 1. Clone the repository
git clone <repository-url>
cd payment-gateway-simulator

# 2. Build and run with Docker Compose (SQL Server + RabbitMQ + all services)
docker-compose up -d --build

# 3. Verify services are running
docker-compose ps

# 4. Check logs
docker-compose logs -f

# 5. Stop services
docker-compose down
```

**سرویس‌ها پس از اجرا:**
- Payment API: http://localhost:5001/swagger
- Gateway API: http://localhost:5002/swagger
- RabbitMQ UI: http://localhost:15672 (guest/guest)
- SQL Server: localhost:1433 (sa / PaymentGateway@123)

✅ **مزایا:**
- تمام وابستگی ها شامل می شود
- در Docker containers جدا اجرا می شود
- شبیه تر به Production

---

## 🖥️ گزینه 2: راه اندازی محلی

### پیش نیازها

```
✅ .NET 8.0 SDK یا بالاتر
✅ Visual Studio 2022+ یا VS Code
✅ Git
✅ RabbitMQ
```

### مرحله 1: نصب RabbitMQ

#### Windows - با Docker

```powershell
docker run -d `
  --name rabbitmq `
  -p 5672:5672 `
  -p 15672:15672 `
  rabbitmq:3.12-management

# دسترسی به Management UI
# http://localhost:15672
# Username: guest
# Password: guest
```

#### Windows - بدون Docker

1. دانلود از [rabbitmq.com](https://www.rabbitmq.com/download.html)
2. نصب Erlang Runtime
3. نصب RabbitMQ
4. شروع Service

#### macOS

```bash
brew install rabbitmq
brew services start rabbitmq
```

#### Linux (Ubuntu/Debian)

```bash
sudo apt-get update
sudo apt-get install rabbitmq-server
sudo systemctl start rabbitmq-server
```

### مرحله 2: Build کردن Solution

```bash
# Navigate to project directory
cd PaymentGateway

# Restore NuGet packages
dotnet restore

# Build solution
dotnet build

# Verify build succeeded
dotnet build --no-restore --configuration Release
```

### مرحله 3: اجرای Payment Service

```bash
cd src/PaymentService

# Create and apply migrations
dotnet ef database create

# Run the service
dotnet run

# Output should show:
# info: Microsoft.Hosting.Lifetime[14]
#       Now listening on: https://localhost:5001
#       Now listening on: http://localhost:5001
```

### مرحله 4: اجرای Gateway Service

**در Terminal دیگری:**

```bash
cd src/GatewayService

# Create database
dotnet ef database create

# Run the service
dotnet run

# Output should show:
# info: Microsoft.Hosting.Lifetime[14]
#       Now listening on: https://localhost:5002
```

### مرحله 5: اجرای Notification Service

**در Terminal سوم:**

```bash
cd src/NotificationService

# Run the service
dotnet run

# Output should show:
# info: NotificationService.Services.PaymentEventConsumer[0]
#       RabbitMQ consumer started, waiting for messages...
```

---

## ✅ تأیید راه اندازی

### 1. بررسی Services

```bash
# Payment Service Status
curl https://localhost:5001/swagger -k

# Gateway Service Status
curl https://localhost:5002/swagger -k

# RabbitMQ Status
curl http://localhost:15672/api/overview \
  -u guest:guest
```

### 2. بررسی Databases

```bash
# SQL Server - بررسی وجود دیتابیس‌ها (با sqlcmd یا SSMS)
# PaymentDB → جدول Transactions
# GatewayDB → جدول PaymentLogs
```

### 3. بررسی RabbitMQ

```
http://localhost:15672
Username: guest
Password: guest

چک کنید:
- Connections: 1
- Channels: 1
- Queues: payment.events
```

### 4. بررسی Hangfire Dashboard

```
http://localhost:5001/hangfire

چک کنید:
- Recurring Jobs: payment-expiration-job
- Status: Running
- Frequency: */30 * * * * *
```

---

## 🧪 تست سریع

### با PowerShell

```powershell
# 1. Get Token
$response = Invoke-RestMethod -Uri "https://localhost:5001/api/payment/get-token" `
  -Method POST `
  -ContentType "application/json" `
  -SkipCertificateCheck `
  -Body @{
    terminalNo = "TERM001"
    amount = 100000
    redirectUrl = "http://localhost/callback"
    reservationNumber = "RES001"
    phoneNumber = "09123456789"
  } | ConvertTo-Json

$token = ($response | ConvertFrom-Json).token

Write-Host "Token: $token"

# 2. Process Payment
Invoke-RestMethod -Uri "https://localhost:5002/api/gateway/pay/$token" `
  -Method GET `
  -SkipCertificateCheck

# 3. Verify Payment
Invoke-RestMethod -Uri "https://localhost:5001/api/payment/verify" `
  -Method POST `
  -ContentType "application/json" `
  -SkipCertificateCheck `
  -Body @{
    token = $token
    appCode = "APP001"
  } | ConvertTo-Json
```

### با cURL

```bash
# 1. Get Token
curl -X POST https://localhost:5001/api/payment/get-token \
  -H "Content-Type: application/json" \
  -k \
  -d '{
    "terminalNo": "TERM001",
    "amount": 100000,
    "redirectUrl": "http://localhost/callback",
    "reservationNumber": "RES001",
    "phoneNumber": "09123456789"
  }'

# 2. Copy token and Process Payment
curl -X GET "https://localhost:5002/api/gateway/pay/{TOKEN_HERE}" -k

# 3. Verify Payment
curl -X POST https://localhost:5001/api/payment/verify \
  -H "Content-Type: application/json" \
  -k \
  -d '{
    "token": "{TOKEN_HERE}",
    "appCode": "APP001"
  }'
```

### با Postman

1. **Import Collection**
   - File → Import → Select `PaymentGateway.postman_collection.json`

2. **GetToken Request**
   ```
   POST https://localhost:5001/api/payment/get-token
   
   {
     "terminalNo": "TERM001",
     "amount": 100000,
     "redirectUrl": "http://localhost/callback",
     "reservationNumber": "RES001",
     "phoneNumber": "09123456789"
   }
   ```

3. **Process Payment**
   ```
   GET https://localhost:5002/api/gateway/pay/{token}
   ```

4. **Verify Payment**
   ```
   POST https://localhost:5001/api/payment/verify
   
   {
     "token": "{token}",
     "appCode": "APP001"
   }
   ```

---

## 📊 Monitoring و Debugging

### Hangfire Dashboard

```
http://localhost:5001/hangfire

Features:
- Real-time job processing
- Recurring jobs schedule
- Failed jobs inspection
- Retry mechanism
```

### RabbitMQ Management

```
http://localhost:15672
Username: guest
Password: guest

Monitor:
- Queue depths
- Message rates
- Consumer connections
- Memory usage
```

### Application Logs

```
Payment Service:
- Terminal output
- All HTTP requests
- Database operations
- RabbitMQ publishing

Gateway Service:
- Terminal output
- Payment simulation logs
- HTTP requests to Payment Service

Notification Service:
- Terminal output
- Event consumption logs
- Callback sending status
```

### Database Inspection

```bash
# SQL Server - با sqlcmd (Windows)
sqlcmd -S . -d PaymentDB -Q "SELECT Id, Token, Status, Amount FROM Transactions"
sqlcmd -S . -d PaymentDB -Q "SELECT * FROM Transactions WHERE Status = 3"  # Expired
```

---

## 🔧 Troubleshooting

### مشکل 1: RabbitMQ Connection Refused

```
Error: Connection refused at localhost:5672
```

**حل:**
```bash
# Check if RabbitMQ is running
docker ps | grep rabbitmq

# Or start it
docker run -d -p 5672:5672 -p 15672:15672 rabbitmq:3.12-management
```

### مشکل 2: Port Already in Use

```
Error: Address already in use at 5001
```

**حل:**
```powershell
# Find process using port 5001
netstat -ano | findstr :5001

# Kill process
taskkill /PID <PID> /F

# Or change port in Program.cs
app.Run("https://localhost:5001");  // Change 5001 to different port
```

### مشکل 3: Database Connection Failed

```
Error: Cannot connect to SQL Server
```

**حل:**
```bash
# Docker: مطمئن شوید sqlserver healthy است
docker-compose ps

# Local: SQL Server را اجرا کنید و Connection String را در appsettings بررسی کنید
```

### مشکل 4: Certificate Error

```
Error: SSL: CERTIFICATE_VERIFY_FAILED
```

**حل:**
```bash
# For testing, bypass certificate validation
# Use -k or --insecure flag in curl
curl -k https://localhost:5001/...

# In Postman: Settings → SSL Certificate Verification → OFF
```

### مشکل 5: Service Won't Start

```
Error: Build failed
```

**حل:**
```bash
# Clean and rebuild
dotnet clean
dotnet restore
dotnet build

# Check for compilation errors
dotnet build -c Debug -v detailed
```

---

## 🌐 مشاهده Swagger UI

### Payment Service
```
https://localhost:5001/swagger/index.html
```

### Gateway Service
```
https://localhost:5002/swagger/index.html
```

### Features:
- Try-it-out: تست کردن API ها
- Schema: مشاهده Request/Response
- Download: OpenAPI JSON

---

## 📝 تغییر Configuration

### appsettings.json

**Payment Service:**
```json
{
  "RabbitMQ": {
    "Host": "localhost",
    "Port": 5672,
    "Username": "guest",
    "Password": "guest"
  }
}
```

**Gateway Service:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=gateway.db"
  }
}
```

**Notification Service:**
```json
{
  "RabbitMQ": {
    "Host": "localhost",
    "Port": 5672,
    "Username": "guest",
    "Password": "guest"
  }
}
```

---

## 🚀 بعد از Setup

### 1. اجرای Integration Tests
```bash
dotnet test
```

### 2. ایجاد Backup
```bash
# Backup databases
cp src/PaymentService/payment.db backup/payment_$(date +%Y%m%d).db
cp src/GatewayService/gateway.db backup/gateway_$(date +%Y%m%d).db
```

### 3. مطالعه Documentation
- README.md: مرور کلی
- ARCHITECTURE.md: معماری تفصیلی
- API Endpoints: Swagger UI

### 4. اصلاح برای محیط Personal
```csharp
// Program.cs - اگر می خواهید Port دیگری استفاده کنید
app.Run("https://localhost:5999");  // Custom port
```

---

## 📚 Resources

- [ASP.NET Core 8.0 Documentation](https://docs.microsoft.com/aspnet/core)
- [Entity Framework Core 8.0](https://docs.microsoft.com/ef/core)
- [RabbitMQ Getting Started](https://www.rabbitmq.com/getstarted.html)
- [Hangfire Documentation](https://docs.hangfire.io)

---

**برای هرگونه مشکل، لطفا README.md و ARCHITECTURE.md را مطالعه کنید.**
