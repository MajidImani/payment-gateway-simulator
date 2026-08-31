# معماری پروژه Payment Gateway Simulator

## ۱. چرا میکروسرویس؟

سه مرز دامنه‌ای مشخص وجود دارد:

- **Payment Service** — سیستم رکورد (Source of Truth) برای تراکنش‌ها
- **Gateway Service** — شبیه‌ساز بانک/PSP خارجی
- **Notification Service** — Side-effect (Callback) بدون coupling به مسیر اصلی

هر سرویس Database مجزا دارد (`PaymentDB`, `GatewayDB`) و Notification بدون DB کار می‌کند.

## ۲. الگوی ارتباط

```
[Client] --HTTP--> [Payment Service] --HTTP--> [Gateway Service]
                         |                           |
                         |                    validate + update-status
                         v
                    [RabbitMQ] --event--> [Notification Service] --HTTP--> [Merchant Callback]
```

- **همزمان (HTTP):** عملیاتی که پاسخ فوری نیاز دارند (validate, update-status, verify)
- **ناهمگام (RabbitMQ):** رویداد `PaymentProcessedEvent` پس از commit وضعیت

## ۳. Clean Architecture در Payment Service

```
Presentation (Controllers, Middleware)
    ↓
Application (Use Cases / MediatR Handlers)
    ↓
Domain (Transaction Entity + Business Rules)
    ↓
Infrastructure (EF Core, RabbitMQ, Hangfire)
```

Use Caseها:
- `CreatePaymentToken` — ایجاد Token
- `ValidatePaymentToken` — اعتبارسنجی قبل از پردازش Gateway
- `VerifyPayment` — استعلام نتیجه
- `UpdatePaymentStatus` — به‌روزرسانی + Publish Event
- `ExpireTransactions` — Background Job

## ۴. State Machine تراکنش

```
Pending ──→ Success
   │    ──→ Failed
   └──→ Expired
```

قوانین Domain در Entity:
- `Complete()` فقط از Pending
- `Expire()` فقط از Pending
- `IsExpired()` بر اساس CreatedAt + ExpirationMinutes

## ۵. اعتبارسنجی Token در Gateway

Gateway قبل از شبیه‌سازی پرداخت، `GET /api/payment/validate/{token}` را فراخوانی می‌کند تا:
- Token نامعتبر/منقضی/پردازش‌شده رد شود
- `Amount` و `RedirectUrl` از Payment Service دریافت شود

Payment Service تنها Source of Truth وضعیت Token است.

## ۶. Notification Service — Reliability

- **Idempotency:** `ProcessedEventTracker` از پردازش تکراری جلوگیری می‌کند
- **Retry:** حداکثر 3 تلاش برای خطاهای موقت Callback (5xx, timeout)
- **DLQ:** پیام‌های نامعتبر یا exhausted-retry به `payment.events.dlq` می‌روند
- **تفکیک خطا:** 4xx = permanent failure (Ack), 5xx = transient (Retry)

## ۷. Docker Compose

استک کامل شامل:
- SQL Server 2022
- RabbitMQ 3.12 (Management)
- Payment, Gateway, Notification Services

Hostnameها در Production appsettings با نام سرویس‌های Docker هم‌خوان هستند (`sqlserver`, `rabbitmq`, `payment-service`).

## ۸. چالش‌ها و Trade-offها

| موضوع | تصمیم فعلی | بهبود آینده |
|---|---|---|
| Event Publishing | Publish بعد از Save | Transactional Outbox |
| Hangfire Storage | In-Memory | SQL Server Storage |
| Idempotency | In-Memory Cache | Redis / DB |
| Internal API Security | بدون Auth | API Key / mTLS |

## ۹. اگر زمان بیشتری بود

1. Transactional Outbox برای تضمین delivery رویداد
2. Integration Tests end-to-end
3. Polly (Retry/Circuit Breaker) روی HttpClient
4. OpenTelemetry و Health Checks
5. EF Core Migrations به‌جای EnsureCreated
