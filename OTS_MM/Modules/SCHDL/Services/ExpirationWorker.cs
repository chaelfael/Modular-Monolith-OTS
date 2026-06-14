using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Modules.INV.Interface;
using Modules.ORDER.Interface;
using Modules.SCHEDULE.Data;
using Modules.SCHEDULE.Interface;
using Modules.Shared.Dto;


namespace OTS_SCHEDULE.Services
{
    // Inheriting from BackgroundService makes this run continuously
    public class ExpirationWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ExpirationWorker> _logger;


        // We inject the ScopeFactory just like we did in the RabbitMQ Listener!
        public ExpirationWorker(IServiceScopeFactory scopeFactory, ILogger<ExpirationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
 
        }



        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("--> [Modular Monolith] Expiration Worker Started. Polling every 10 seconds...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try 
                {
                    await ProcessExpiredOrders();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"--> [Worker Warning] Database overloaded or timed out: {ex.Message}");
                }
                
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        private async Task ProcessExpiredOrders()
        {
            // Create a fresh, safe scope for this exact 10-second tick
            using (var scope = _scopeFactory.CreateScope())
            {
                // 1. Resolve our contexts and services FROM THE SCOPE
                var context = scope.ServiceProvider.GetRequiredService<SchdlDbContext>();
                
                // We directly grab the Order module's interface!
                var orderTrService = scope.ServiceProvider.GetRequiredService<IOrderTrService>();
                var ticketTrService = scope.ServiceProvider.GetRequiredService<ITicketTrService>();

                // 2. THE QUERY
                var expiredTasks = await context.ScheduleTasks
                    .Where(s => s.Status == "WAITING_EXECUTION" && s.ExecuteAt <= DateTime.UtcNow)
                    .ToListAsync();

                if (expiredTasks.Any())
                {
                    _logger.LogInformation($"--> Found {expiredTasks.Count} expired orders. Processing instantly...");

                    foreach (var task in expiredTasks)
                    {
                        // 3. CROSS-MODULE COMMUNICATION (Direct Memory Call!)
                        // We skip RabbitMQ entirely and just trigger the Order module's cancellation logic directly.
                        // (Make sure this matches the actual method name in your IOrderTrService)
                        await orderTrService.ExpireOrder(new ExpireCancelOrderPayload { OrderNo = task.OrderNo });
                        await ticketTrService.CancelExpiredOrder(new ExpireCancelOrderPayload { OrderNo = task.OrderNo });

                        // 4. Lock it down
                        task.Status = "EXPIRED";
                        _logger.LogInformation($"--> Canceled Order: {task.OrderNo}");
                    }

                    // 5. Save all the status updates to the Schedule database
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}