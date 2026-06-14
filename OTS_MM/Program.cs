using Microsoft.EntityFrameworkCore;
using Asp.Versioning;
using StackExchange.Redis;
using System.Text.Json.Serialization;

// Using statements for your new Modular folder structure
using Modules.INV.Data;
using Modules.INV.Services;
using Modules.INV.Interface;
using Modules.ORDER.Data;
using Modules.ORDER.Services;
using OTS_SCHEDULE.Services;
using Modules.ORDER.Interface;
using Modules.SCHEDULE.Interface;
using Modules.SCHEDULE.Services;
using Modules.SCHEDULE.Data;

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------
// 1. GENERAL API SETUP
// ----------------------------------------------------
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies()); 

// THE FIX: Prevent JSON Infinite Loops (Circular References) for Entity Framework
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
}).AddMvc();

// ----------------------------------------------------
// 2. REDIS GATEKEEPER CONFIGURATION
// ----------------------------------------------------
// We KEEP Redis! It is still incredibly useful for caching and gatekeeping 
// high-volume ticket requests, even in a monolith.
var redisConnectionString = builder.Configuration["RedisConnection"] ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(sp => 
    ConnectionMultiplexer.Connect(redisConnectionString));

// ----------------------------------------------------
// 3. DATABASE CONFIGURATION (UNIFIED DATABASE)
// ----------------------------------------------------
var monolithConStr = builder.Configuration.GetConnectionString("MonolithConStr");

// Notice both contexts use the EXACT SAME connection string!
builder.Services.AddDbContext<InvDbContext>(opt => opt.UseNpgsql(monolithConStr));
builder.Services.AddDbContext<OrderDbContext>(opt => opt.UseNpgsql(monolithConStr));
builder.Services.AddDbContext<SchdlDbContext>(opt => opt.UseNpgsql(monolithConStr));

// ----------------------------------------------------
// 4. MODULE: INVENTORY
// ----------------------------------------------------
builder.Services.AddScoped<ITicketCacheService, TicketCacheService>();
// builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<ITicketTrService, TicketTrService>(); 

// ----------------------------------------------------
// 5. MODULE: ORDER
// ----------------------------------------------------
// builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderTrService, OrderTrService>();
builder.Services.AddScoped<IOrderTrObService, OrderTrObService>();

// ----------------------------------------------------
// 6. MODULE: SCHEDULE
// ----------------------------------------------------
// Instead of a separate microservice, the schedule module runs as a Background Service 
// inside the monolith to clean up expired orders.
builder.Services.AddScoped<ISchdlTrService, SchdlTrService>();
builder.Services.AddHostedService<ExpirationWorker>();

// REMOVED: RabbitMQClient, MessageBusSubscriber, IMessageBusClient

var app = builder.Build();

// ----------------------------------------------------
// DATABASE MIGRATION, SEEDING & CACHE WARMING
// ----------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var invContext = services.GetRequiredService<InvDbContext>();
    var orderContext = services.GetRequiredService<OrderDbContext>();
    var schdlContext = services.GetRequiredService<SchdlDbContext>();
    var cacheService = services.GetRequiredService<ITicketCacheService>(); 
    var isProd = app.Environment.IsProduction();

    // 1. Run Migrations & Seed DB for BOTH modules
    Modules.INV.Data.PrepDb.SeedData(invContext, isProd);
    // Modules.ORDER.Data.PrepDb.SeedOrderData(orderContext, isProd);

    // 2. The Cache Warmer
    try 
    {
        Console.WriteLine("--> Warming up Redis Cache...");
        var availableStocks = invContext.Tickets
            .Where(t => t.Status == "AVAILABLE")
            .GroupBy(t => t.TicketClass.TicketClassCode)
            .Select(g => new { TicketClassCode = g.Key, AvailableCount = g.Count() })
            .ToList();

        foreach (var stock in availableStocks)
        {
            cacheService.InitializeTicketsAsync(stock.TicketClassCode, stock.AvailableCount).GetAwaiter().GetResult();
            Console.WriteLine($"--> [Gatekeeper Armed] Loaded {stock.AvailableCount} tickets for {stock.TicketClassCode}.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"--> Cache Warming Failed: {ex.Message}");
    }
}

Console.WriteLine($"--> Redis Connection: {redisConnectionString}");
// REMOVED: RabbitMQ Host Logging

// ----------------------------------------------------
// HTTP PIPELINE
// ----------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers(); 

app.Run();