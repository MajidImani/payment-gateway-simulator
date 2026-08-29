# 🎯 Use Case / Handler Pattern و Entity Business Logic

## 📋 نمای کلی

پیاده‌سازی **Use Case / Handler Pattern** با **MediatR** و **Entity Business Logic**.

---

## 1️⃣ Entity Business Logic

### قبل (Anemic Model)
```csharp
❌ Entity صرفاً data holder بود
❌ Business logic در Service بود
❌ تکرار logic در چند جا
❌ سخت برای maintain
```

### بعد (Rich Domain Model)
```csharp
✅ Entity شامل business logic
✅ تمام قواعد business در Entity
✅ Single source of truth
✅ آسان برای maintain
```

### مثال: Transaction Entity

```csharp
public class Transaction
{
    // ✅ Domain Method: Check expiration
    public bool IsExpired() => 
        Status == PaymentStatus.Pending && 
        (DateTime.UtcNow - CreatedAt).TotalMinutes > EXPIRATION_MINUTES;

    // ✅ Domain Method: Check validity
    public bool IsValid() => 
        !IsExpired() && Status == PaymentStatus.Pending;

    // ✅ Domain Method: Complete transaction
    public void Complete(PaymentStatus finalStatus, string? rrn = null)
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot complete");
        
        Status = finalStatus;
        Rrn = rrn;
        UpdatedAt = DateTime.UtcNow;
    }

    // ✅ Domain Method: Expire transaction
    public void Expire()
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException("Cannot expire");
        
        Status = PaymentStatus.Expired;
        UpdatedAt = DateTime.UtcNow;
    }

    // ✅ Domain Method: Set verification
    public void SetAppCode(string appCode)
    {
        if (string.IsNullOrWhiteSpace(appCode))
            throw new ArgumentException("AppCode cannot be empty");
        
        AppCode = appCode;
        UpdatedAt = DateTime.UtcNow;
    }

    // ✅ Domain Method: Validate input
    public static void ValidateCreationData(string terminalNo, decimal amount, 
                                           string phoneNumber, string redirectUrl)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be > 0");
        
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number empty");
        
        // ... more validations
    }

    // ✅ Domain Method: Get summary
    public TransactionSummary GetSummary() => new()
    {
        Id = Id,
        Token = Token,
        Amount = Amount,
        Status = Status,
        Rrn = Rrn,
        IsValid = IsValid(),
        IsExpired = IsExpired(),
        MinutesElapsed = (int)(DateTime.UtcNow - CreatedAt).TotalMinutes
    };
}

// ✅ Value Object
public record TransactionSummary
{
    public Guid Id { get; set; }
    public string Token { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? Rrn { get; set; }
    public bool IsValid { get; set; }
    public bool IsExpired { get; set; }
    public int MinutesElapsed { get; set; }
}
```

---

## 2️⃣ Use Case / Handler Pattern (MediatR)

### معماری

```
Request → MediatR → Handler → Business Logic → Response
         ↓
      Pipeline
```

### استفاده از MediatR

```csharp
// Request (Input)
public class CreatePaymentTokenRequest : IRequest<GetTokenResponse>
{
    public string TerminalNo { get; set; }
    public decimal Amount { get; set; }
    // ... other fields
}

// Handler (Business Logic)
public class CreatePaymentTokenHandler : IRequestHandler<CreatePaymentTokenRequest, GetTokenResponse>
{
    public async Task<GetTokenResponse> Handle(CreatePaymentTokenRequest request, CancellationToken cancellationToken)
    {
        // Business logic here
    }
}

// Usage in Service
var response = await _mediator.Send(new CreatePaymentTokenRequest { /* ... */ });
```

---

## 3️⃣ Use Cases پیاده‌سازی شده

### Use Case 1: Create Payment Token

**Request:**
```csharp
public class CreatePaymentTokenRequest : IRequest<GetTokenResponse>
{
    public string TerminalNo { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string RedirectUrl { get; set; } = string.Empty;
    public string ReservationNumber { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}
```

**Handler:**
```csharp
public class CreatePaymentTokenHandler : IRequestHandler<CreatePaymentTokenRequest, GetTokenResponse>
{
    public async Task<GetTokenResponse> Handle(CreatePaymentTokenRequest request, 
                                              CancellationToken cancellationToken)
    {
        // Step 1: Validate using entity domain logic
        Transaction.ValidateCreationData(request.TerminalNo, request.Amount, 
                                        request.PhoneNumber, request.RedirectUrl);
        
        // Step 2: Create transaction
        var transaction = new Transaction { /* ... */ };
        
        // Step 3: Save
        await _unitOfWork.Transactions.AddAsync(transaction);
        await _unitOfWork.SaveChangesAsync();
        
        // Step 4: Return response
        return new GetTokenResponse { IsSuccess = true, Token = token };
    }
}
```

**Usage:**
```csharp
// در Service یا Controller
var createRequest = new CreatePaymentTokenRequest 
{ 
    TerminalNo = "T1",
    Amount = 100000,
    // ... 
};

var response = await _mediator.Send(createRequest);
```

---

### Use Case 2: Verify Payment

**Handler:**
```csharp
public class VerifyPaymentHandler : IRequestHandler<VerifyPaymentRequest, VerifyResponse>
{
    public async Task<VerifyResponse> Handle(VerifyPaymentRequest request, CancellationToken cancellationToken)
    {
        // Get transaction
        var transaction = await _unitOfWork.Transactions.GetByTokenAsync(request.Token.ToString());
        
        if (transaction == null)
            return new VerifyResponse { IsSuccess = false };
        
        // Use domain logic: IsExpired()
        if (transaction.IsExpired())
        {
            transaction.Expire();  // Domain method
            _unitOfWork.Transactions.Update(transaction);
            await _unitOfWork.SaveChangesAsync();
            return new VerifyResponse { IsSuccess = false, Status = "Expired" };
        }
        
        // Set app code using domain method
        transaction.SetAppCode(request.AppCode);  // Domain method
        _unitOfWork.Transactions.Update(transaction);
        await _unitOfWork.SaveChangesAsync();
        
        return new VerifyResponse { IsSuccess = true, Status = transaction.Status.ToString() };
    }
}
```

---

### Use Case 3: Update Payment Status

**Handler:**
```csharp
public class UpdatePaymentStatusHandler : IRequestHandler<UpdatePaymentStatusRequest, bool>
{
    public async Task<bool> Handle(UpdatePaymentStatusRequest request, CancellationToken cancellationToken)
    {
        var transaction = await _unitOfWork.Transactions.GetByTokenAsync(request.Token.ToString());
        
        if (transaction == null)
            return false;
        
        // Use domain method: Complete()
        var finalStatus = request.IsSuccess ? PaymentStatus.Success : PaymentStatus.Failed;
        transaction.Complete(finalStatus, request.Rrn);  // Domain method
        
        _unitOfWork.Transactions.Update(transaction);
        await _unitOfWork.SaveChangesAsync();
        
        // Publish event
        await PublishPaymentProcessedEventAsync(transaction);
        
        return true;
    }
}
```

---

### Use Case 4: Expire Old Transactions

**Handler:**
```csharp
public class ExpireTransactionsHandler : IRequestHandler<ExpireTransactionsRequest, int>
{
    public async Task<int> Handle(ExpireTransactionsRequest request, CancellationToken cancellationToken)
    {
        // Get expired transactions
        var expiredTransactions = await _unitOfWork.Transactions
            .GetExpiredTransactionsAsync(2);
        
        if (!expiredTransactions.Any())
            return 0;
        
        // Use domain logic for each: IsExpired()
        foreach (var transaction in expiredTransactions)
        {
            transaction.Expire();  // Domain method
        }
        
        _unitOfWork.Transactions.UpdateRange(expiredTransactions);
        await _unitOfWork.SaveChangesAsync();
        
        return expiredTransactions.Count;
    }
}
```

---

## 4️⃣ Dependency Injection

### Program.cs

```csharp
// Register MediatR with all handlers in assembly
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// MediatR automatically discovers all:
// - IRequest<T> and IRequestHandler<T, R>
// - INotification and INotificationHandler<T>
// - Pipeline behaviors
```

---

## 5️⃣ Flow: Request → Handler → Response

### مثال کامل

```csharp
// 1. Controller receives request
[HttpPost("get-token")]
public async Task<IActionResult> GetToken([FromBody] GetTokenRequest request)
{
    // 2. Service creates MediatR request
    var createTokenRequest = new CreatePaymentTokenRequest
    {
        TerminalNo = request.TerminalNo,
        Amount = request.Amount,
        // ...
    };
    
    // 3. Send through MediatR
    var response = await _mediator.Send(createTokenRequest);
    
    // 4. Return to controller
    return Ok(response);
}

// 5. MediatR Handler processes
public class CreatePaymentTokenHandler : IRequestHandler<CreatePaymentTokenRequest, GetTokenResponse>
{
    public async Task<GetTokenResponse> Handle(CreatePaymentTokenRequest request, 
                                              CancellationToken cancellationToken)
    {
        // 6. Use entity domain logic
        Transaction.ValidateCreationData(...);  // Domain validation
        
        var transaction = new Transaction { /* ... */ };
        
        // 7. Use repository
        await _unitOfWork.Transactions.AddAsync(transaction);
        await _unitOfWork.SaveChangesAsync();
        
        // 8. Return response
        return new GetTokenResponse { IsSuccess = true, Token = token };
    }
}
```

---

## 6️⃣ فوایید

### Entity Business Logic
```
✅ Encapsulation: Logic مربوط به Entity در Entity
✅ Consistency: تمام operations از طریق methods
✅ Validation: Business rules enforced at entity level
✅ Reusability: Methods usable در هر جا
✅ Maintainability: Single source of truth
```

### Use Case / Handler Pattern
```
✅ Single Responsibility: هر handler یک use case
✅ Testability: Handlers easily mockable
✅ Separation: Business logic از infrastructure
✅ Reusability: Handlers من service، job، event handler
✅ Pipeline: Cross-cutting concerns (logging, validation)
```

---

## 7️⃣ مثالهای Domain Methods استفاده

### قبل (Procedural)
```csharp
// ❌ Service
if (transaction.Status == PaymentStatus.Pending && 
    (DateTime.UtcNow - transaction.CreatedAt).TotalMinutes > 2)
{
    transaction.Status = PaymentStatus.Expired;
    transaction.UpdatedAt = DateTime.UtcNow;
}
```

### بعد (Domain-Driven)
```csharp
// ✅ Service
if (transaction.IsExpired())
{
    transaction.Expire();  // Domain method
}
```

---

## 8️⃣ Handler Pipeline (Optional Behaviors)

```csharp
// Custom behavior for logging
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(TRequest request, 
                                       RequestHandlerDelegate<TResponse> next, 
                                       CancellationToken cancellationToken)
    {
        _logger.LogInformation("Handling {RequestName}", typeof(TRequest).Name);
        var response = await next();
        _logger.LogInformation("Handled {RequestName}", typeof(TRequest).Name);
        return response;
    }
}

// Registration
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
```

---

## 9️⃣ ساختار فایل‌ها

```
PaymentService/
├── Entities/
│   └── Transaction.cs          ← Domain Logic (IsExpired, Complete, etc)
├── UseCases/
│   ├── CreatePaymentTokenUseCase.cs
│   ├── VerifyPaymentUseCase.cs
│   ├── UpdatePaymentStatusUseCase.cs
│   └── ExpireTransactionsUseCase.cs
├── Services/
│   └── PaymentService.cs       ← Facade (delegates to MediatR)
└── Controllers/
    └── PaymentController.cs    ← Calls Service
```

---

## 🔟 خلاصه

```
┌─────────────────────────────────────────────────┐
│     Entity Business Logic + Use Case Pattern    │
├─────────────────────────────────────────────────┤
│ ✅ Rich Domain Model                            │
│ ✅ Single Responsibility                        │
│ ✅ Separation of Concerns                       │
│ ✅ Easy to Test                                 │
│ ✅ Maintainable Code                            │
│ ✅ Reusable Components                          │
│ ✅ Clear Intent                                 │
└─────────────────────────────────────────────────┘
```

---

## استفاده

### Request
```csharp
var request = new CreatePaymentTokenRequest
{
    TerminalNo = "TERM001",
    Amount = 100000,
    RedirectUrl = "http://localhost/callback",
    ReservationNumber = "RES001",
    PhoneNumber = "09123456789"
};
```

### Send via MediatR
```csharp
var response = await _mediator.Send(request);
```

### Domain Methods استفاده شده
```csharp
transaction.IsExpired()           // Domain method
transaction.IsValid()             // Domain method
transaction.Complete(status, rrn) // Domain method
transaction.Expire()              // Domain method
transaction.SetAppCode(code)      // Domain method
```

---

**معماری تکمیل شده با Use Cases و Entity Logic! 🎉**
