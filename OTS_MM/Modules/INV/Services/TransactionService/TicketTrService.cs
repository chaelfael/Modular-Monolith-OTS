
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Modules.INV.Interface;
using Modules.INV.Data;
using Modules.INV.DTO;
using Modules.INV.Models;
using Modules.Shared.Dto;

namespace Modules.INV.Services
{
    public class TicketTrService : ITicketTrService
    {
        private readonly InvDbContext _context;
        private readonly ITicketCacheService _cacheService;

        public TicketTrService(InvDbContext context, ITicketCacheService cacheService)
        {
            _context = context;
            _cacheService = cacheService;
        }

        public async Task<AfterOrderInitiatedEventObj> PlaceTickets(OrderInitiatedEventObj reqObj)
        {
            // 1. Fetch the tickets WITH their linked class data
            List<Ticket> AvalTicket = await _context.Tickets
                .Include(t => t.TicketClass) // <-- THE FIX: Tells EF Core to load the TicketClass so Price isn't null!
                .Where(t => t.TicketClass.TicketClassCode == reqObj.CategoryCode && t.Status == "AVAILABLE")
                .OrderBy(t => t.TicketId)    // <-- THE FIX: Solves the yellow warning
                .Take(reqObj.Quantity)
                .ToListAsync();

            if (AvalTicket.Count < reqObj.Quantity)
            {
                throw new Exception("Not enough tickets available");
            }

            // 2. Process the lock
            foreach (var ticket in AvalTicket)
            {
                ticket.Status = "RESERVED"; // Changed from "SOLD" to "RESERVED" per standard soft-lock logic
                ticket.ReservedByOrderNo = reqObj.OrderNo;
            }

            // This will now work perfectly because .TicketClass is no longer null!
            decimal price = AvalTicket.Sum(t => t.TicketClass.Price);

            // 3. Save the changes to the database
            await _context.SaveChangesAsync();
            Console.WriteLine($"--> SUCCESS: Reserved {reqObj.Quantity} tickets for {reqObj.OrderNo}.");

            // 4. Publish the success message back to the Message Bus
            var eventMessage = new AfterOrderInitiatedEventObj
            {
                TicketNo = AvalTicket.Select(t => t.TicketNumber).ToList(),
                Price = price
            };

         

            return eventMessage;
        }

        public async Task<string> CancelExpiredOrder(ExpireCancelOrderPayload request)
        {
            var orderNo = request.OrderNo;

            // 1. Fetch the tickets that are reserved by this order number
            List<Ticket> reservedTickets = await _context.Tickets
                 .Include(t => t.TicketClass)
                 .Where(t => t.ReservedByOrderNo == orderNo && t.Status == "RESERVED")
                 .ToListAsync();

            if (reservedTickets.Count == 0)
            {
                Console.WriteLine($"--> No reserved tickets found for OrderNo: {orderNo}");
                return orderNo;
            }
            var ticketClassCode = reservedTickets.First().TicketClass.TicketClassCode;

            // 2. Update the status back to AVAILABLE and clear the ReservedByOrderNo
            foreach (var ticket in reservedTickets)
            {
                // Cold Storage Update (PostgreSQL)
                ticket.Status = "AVAILABLE";
                ticket.ReservedByOrderNo = "";

            }
            await _cacheService.ReturnTicketAsync(ticketClassCode, reservedTickets.Count);

            // 3. Save the changes to the database
            await _context.SaveChangesAsync();

            Console.WriteLine($"--> SUCCESS: Released {reservedTickets.Count} tickets for expired/cancelled order {orderNo}. Redis Incremented.");

            return orderNo;
        }
        public async Task<string> UpdateTicketPayment(string orderNo)
        {
            // 1. Fetch the tickets that are reserved by this order number
            List<Ticket> reservedTickets = await _context.Tickets
                .Where(t => t.ReservedByOrderNo == orderNo && t.Status == "RESERVED")
                .ToListAsync();

            if (reservedTickets.Count == 0)
            {
                Console.WriteLine($"--> No reserved tickets found for OrderNo: {orderNo}");
                return orderNo;
            }

            // 2. Update the status back to AVAILABLE and clear the ReservedByOrderNo
            foreach (var ticket in reservedTickets)
            {
                ticket.Status = "SOLD";
            }

            // 3. Save the changes to the database
            await _context.SaveChangesAsync();
            Console.WriteLine($"--> SUCCESS: Released {reservedTickets.Count} tickets for expired/cancelled order {orderNo}.");

            return orderNo;
        }


    }
}