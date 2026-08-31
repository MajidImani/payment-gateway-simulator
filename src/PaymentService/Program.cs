using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentService.Application.Services;
using PaymentService.Domain.Repositories;
using PaymentService.Infrastructure.BackgroundJobs;
using PaymentService.Infrastructure.Configuration;
using PaymentService.Infrastructure.Data;
using PaymentService.Infrastructure.Data.Repositories;
using PaymentService.Infrastructure.Data.UnitOfWork;
using PaymentService.Presentation.Middleware;
using Shared.Models;
using Shared.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var message = string.Join(" | ",
                context.ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.Exception?.Message : e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

            return new BadRequestObjectResult(new ApiResponse
            {
                IsSuccess = false,
                Message = string.IsNullOrWhiteSpace(message) ? "درخواست نامعتبر است" : message!
            });
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

var apiSettings = builder.Configuration.GetSection("Api").Get<ApiSettings>() ?? new ApiSettings();
var paymentSettings = builder.Configuration.GetSection("Payment").Get<PaymentSettings>() ?? new PaymentSettings();
builder.Services.AddSingleton(apiSettings);
builder.Services.AddSingleton(paymentSettings);

builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var rabbitMQConfig = builder.Configuration.GetSection("RabbitMQ").Get<RabbitMQConfig>() ?? new RabbitMQConfig();
builder.Services.AddSingleton(rabbitMQConfig);
builder.Services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IPaymentService, PaymentApplicationService>();
builder.Services.AddScoped<PaymentExpirationJob>();

builder.Services.AddHangfire(config => config.UseInMemoryStorage());
builder.Services.AddHangfireServer();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    dbContext.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.MapControllers();

app.UseHangfireDashboard();
RecurringJob.AddOrUpdate<PaymentExpirationJob>(
    "payment-expiration-job",
    job => job.Execute(),
    paymentSettings.ExpirationJobCron);

app.Run(apiSettings.BaseUrl);
