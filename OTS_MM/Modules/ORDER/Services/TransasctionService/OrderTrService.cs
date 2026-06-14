using Modules.ORDER.Data;
using Modules.ORDER.Models;
using Modules.ORDER.Dtos;
using Modules.ORDER.Interface;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using System.Net.Http;
using Modules.INV.Interface;
using Modules.Shared.Dto;
using Modules.SCHEDULE.Interface; // ADDED for IHttpClientFactory

namespace Modules.ORDER.Services
{
    public class OrderTrService : IOrderTrService
    {
        private readonly OrderDbContext _context;
   
        private readonly ITicketTrService _ticketTrService;
        private readonly ISchdlTrService _schdlTrService;
        private readonly ITicketCacheService _ticketCacheService;

        // Injected the IHttpClientFactory into the constructor
        public OrderTrService(OrderDbContext context, ITicketCacheService ticketCacheService, ITicketTrService ticketTrService, ISchdlTrService schdlTrService)
        {
            _context = context;
            _ticketCacheService = ticketCacheService;

            _ticketTrService = ticketTrService;
            _schdlTrService = schdlTrService;
        }

        public async Task<string> PlaceOrder(ReqPlaceOrderObj reqObj)
        {
            // ================================================================
            // 1. THE BOUNCER CHECK (Fast Lane to Redis via Inventory API)
            // ================================================================
            bool isAllowed = await _ticketCacheService.TryReserveTicketAsync(reqObj.CategoryCode, reqObj.Quantity);

            if (!isAllowed)
            {
                throw new Exception($"Flash Sale Check Failed: Not enough tickets in Redis Cache.");
            }

            // ================================================================
            // 2. THE BASE LOGIC (Local DB Transaction)
            // ================================================================
            string datePart = DateTime.Now.ToString("yyyyMMdd");
            string randomPart = Guid.NewGuid().ToString().Substring(0, 4).ToUpper();
            string orderNo = $"ORD-{datePart}-{randomPart}";

            var newOrder = new Order
            {
                OrderNo = orderNo,
                CustomerEmail = reqObj.Email,
                OrderDate = DateTime.UtcNow,
                TotalAmount = 0,
                OrderStatus = "INITIATED"
            };

            _context.Orders.Add(newOrder);
            await _context.SaveChangesAsync();

         
            try
            {
                var eventMessage = new OrderInitiatedEventObj
                {
                    OrderNo = orderNo,
                    CategoryCode = reqObj.CategoryCode,
                    Quantity = reqObj.Quantity
                };


                await _schdlTrService.CreateSchedule(eventMessage); // Schedule the expiration task
                AfterOrderInitiatedEventObj afterOrderInitiatedEventObj = await  _ticketTrService.PlaceTickets(eventMessage);
                await AddOrderDetails(afterOrderInitiatedEventObj, orderNo); 


            }
            catch (Exception ex)
            {
                
                throw new Exception($"Failed to ORDER_INITIATED: {ex.Message}", ex);
            }

            return orderNo;
        }

        public async Task<string> AddOrderDetails(AfterOrderInitiatedEventObj reqObj, string orderNo)
        {
            Order order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderNo == orderNo);

            if (order != null)
            {
                order.OrderDetails = reqObj.TicketNo.Select(ticket => new OrderDetail
                {
                    TicketNumber = ticket,
                }).ToList();
                
                order.OrderStatus = "WAITING_PAYMENT";
                order.TotalAmount = reqObj.Price;
                _context.Orders.Update(order);
                await _context.SaveChangesAsync();

                return order.OrderNo;
            }
            
            throw new Exception($"Order with OrderNo {orderNo} not found");
        }

        public async Task<string> ExpireOrder(ExpireCancelOrderPayload expireData)
        {
            Order order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderNo == expireData.OrderNo);

            if (order != null)
            {
                order.OrderStatus = "EXPIRED";
                _context.Orders.Update(order);
                await _context.SaveChangesAsync();

                return order.OrderNo;
            }
            

            return null;
        }

        public async Task<string> CancelOrder(ExpireCancelOrderPayload expireData)
        {
            Order order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderNo == expireData.OrderNo);

            if (order == null)
            {
                throw new Exception($"Order with OrderNo {expireData.OrderNo} not found for cancellation.");
            }
            
            if (order.OrderStatus == "CANCELLED" || order.OrderStatus == "EXPIRED")
            {
                throw new Exception($"Order with OrderNo {expireData.OrderNo} has already been cancelled or expired.");
            }
          
            order.OrderStatus = "CANCELLED";
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();
            
            try
            {
                var eventMessage = new ExpireCancelOrderPayload
                {
                    OrderNo = expireData.OrderNo,
                };

                // // Pack it into the standard envelope
                // var envelope = new IntegrationRabbitMqHandlerObj
                // {
                //     SystemFrom = "OTS_ORDER",
                //     IntegrationMapCode = "ORDER_CANCELLED",
                //     TrxNo = expireData.OrderNo,
                //     Payload = JsonSerializer.Serialize(eventMessage)
                // };

                // // Publish to the queue
                // _messageBusClient.PublishMessage(envelope);
                await _schdlTrService.UpdateScheduleStatus(expireData.OrderNo, "CANCELLED"); // Update the schedule status to prevent expiration logic from running
                await _ticketTrService.CancelExpiredOrder(expireData); // Cancel the reserved tickets in the Inventory Service
            }
            catch (Exception ex)
            {
                // UPDATED: Strict exception throwing instead of WriteLine
                throw new Exception($"Failed to publish ORDER_CANCELLED : {ex.Message}", ex);
            }

            return order.OrderNo;
        }

        public async Task<string> OrderPayment(ReqOrderPaymentObj reqObj)
        {
            // 1. Find the Order
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderNo == reqObj.OrderNo);
            
            if (order == null) 
                throw new Exception($"Order validation failed: OrderNo '{reqObj.OrderNo}' not found.");
                
            if (order.OrderStatus == "PAID") 
                throw new Exception($"Payment rejected: OrderNo '{reqObj.OrderNo}' has already been paid.");
                
            if (order.OrderStatus == "CANCELLED") 
                throw new Exception($"Payment rejected: OrderNo '{reqObj.OrderNo}' is expired or cancelled.");

            // 2. Validate Amount
            if (reqObj.PaidAmount != order.TotalAmount)
            {
                throw new Exception($"Payment rejected: The amount paid (Rp {reqObj.PaidAmount}) does not match the Order Total (Rp {order.TotalAmount}).");
            }

            // 3. Success Logic
            var successfulPayment = new Payment
            {
                OrderId = order.OrderId,
                PaidAmt = reqObj.PaidAmount,
                PaymentMethod = "BANK_TRANSFER",
                PaymentDate = DateTime.UtcNow,
                PaymentStatus = "SUCCESS"
            };

            _context.Payments.Add(successfulPayment);
            order.OrderStatus = "PAID";
            await _context.SaveChangesAsync();

            // 4. Shout to RabbitMQ
            try 
            {
                var payload = new { OrderNo = order.OrderNo };

                await _schdlTrService.UpdateScheduleStatus(order.OrderNo, "EXECUTED");
                await _ticketTrService.UpdateTicketPayment(order.OrderNo); 
           
            }
            catch (Exception ex)
            {
                // UPDATED: Strict exception throwing instead of WriteLine
                throw new Exception($"Failed to publish PAYMENT_SUCCESS: {ex.Message}", ex);
            }

            return "Payment exactly matched and was successful!";
        }
    }
}