using Microsoft.EntityFrameworkCore;
using Modules.INV.Models;

namespace Modules.INV.Data
{
    public class InvDbContext : DbContext
    {
         public InvDbContext(DbContextOptions<InvDbContext> opt) : base(opt)
        {
            
        }

        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<TicketClass> TicketClasses { get; set; }

        // THE MAGIC SAUCE: Locking this context to the inventory schema!
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("INV");
            
            base.OnModelCreating(modelBuilder);
        }
    }
}