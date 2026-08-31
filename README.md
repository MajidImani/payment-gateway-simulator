# Payment Gateway Simulator

شبیه‌ساز درگاه پرداخت با معماری میکروسرویس، شامل APIهای `GetToken` و `Verify`، مدیریت وضعیت تراکنش (Pending, Success, Failed, Expired)، RabbitMQ برای رویدادهای ناهمزمان و Background Job برای انقضای خودکار توکن‌ها.

## معماری

| سرویس | پورت | مسئولیت |
|---|---|---|
| **Payment Service** | 5001 | API پذیرنده، مدیریت Transaction، Hangfire Job، انتشار رویداد |
| **Gateway Service** | 5002 | شبیه‌سازی درگاه بانک (80/20)، اعتبارسنجی Token، به‌روزرسانی وضعیت |
| **Notification Service** | — | Consumer RabbitMQ، Callback به RedirectUrl، DLQ و Retry |
| **SQL Server** | 1433 | دیتابیس PaymentDB و GatewayDB |
| **RabbitMQ** | 5672 / 15672 | صف رویدادها و Dead Letter Queue |

## تکنولوژی‌ها

- ASP.NET Core 8 Web API
- Entity Framework Core + SQL Server
- MediatR (Clean Architecture / Use Cases)
- Hangfire (Recurring Job انقضا)
- RabbitMQ (Event-driven)
- Docker Compose

## اجرای سریع (Docker)

```bash
docker-compose up -d --build
```

سرویس‌ها:
- Payment API: http://localhost:5001/swagger
- Gateway API: http://localhost:5002/swagger
- RabbitMQ UI: http://localhost:15672 (guest/guest)
- Hangfire Dashboard: http://localhost:5001/hangfire

## اجرای محلی

**پیش‌نیاز:** .NET 8 SDK، SQL Server، RabbitMQ

```bash
dotnet restore
dotnet build

# Terminal 1
cd src/PaymentService && dotnet run

# Terminal 2
cd src/GatewayService && dotnet run

# Terminal 3
cd src/NotificationService && dotnet run
```

## جریان پرداخت

1. `POST /api/payment/get-token` → ایجاد Transaction با وضعیت Pending
2. کاربر به `GET /api/gateway/pay/{token}` هدایت می‌شود
3. Gateway ابتدا `GET /api/payment/validate/{token}` را فراخوانی می‌کند
4. پس از شبیه‌سازی، Gateway وضعیت را via `POST /api/payment/update-status` به‌روز می‌کند
5. Payment Service رویداد `PaymentProcessedEvent` را به RabbitMQ منتشر می‌کند
6. Notification Service Callback را به RedirectUrl ارسال می‌کند
7. پذیرنده با `POST /api/payment/verify` نتیجه را استعلام می‌کند

## API Endpoints

### Payment Service (5001)

| Method | Endpoint | توضیح |
|---|---|---|
| POST | `/api/payment/get-token` | ایجاد Token |
| GET | `/api/payment/validate/{token}` | اعتبارسنجی Token (Internal/Gateway) |
| POST | `/api/payment/verify` | تایید پرداخت |
| POST | `/api/payment/update-status` | به‌روزرسانی وضعیت (Internal) |

### Gateway Service (5002)

| Method | Endpoint | توضیح |
|---|---|---|
| GET | `/api/gateway/pay/{token}` | شبیه‌سازی پرداخت |

## Background Job

Recurring Job هر 30 ثانیه تراکنش‌های Pending که بیش از 2 دقیقه از ایجادشان گذشته را Expired می‌کند.

## مستندات بیشتر

- [SETUP_GUIDE.md](SETUP_GUIDE.md) — راه‌اندازی تفصیلی و Troubleshooting
- [ARCHITECTURE.md](ARCHITECTURE.md) — تصمیمات معماری و trade-offها
- [docs/interview-feedback-response.docx](docs/interview-feedback-response.docx) — پاسخ صادقانه بازخورد (Word)
- [docs/interview-feedback-response.pdf](docs/interview-feedback-response.pdf) — پاسخ صادقانه بازخورد (PDF)
- [PaymentGateway.postman_collection.json](PaymentGateway.postman_collection.json) — مجموعه Postman

## Repository

https://github.com/MajidImani/payment-gateway-simulator
