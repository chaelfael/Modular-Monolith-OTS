using Microsoft.EntityFrameworkCore;
using Modules.ORDER.Models;

namespace Modules.ORDER.Data
{
    public class OrderDbContext : DbContext
    {
         public OrderDbContext(DbContextOptions<OrderDbContext>opt) : base (opt)
        {
            
        }

        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Payment> Payments { get; set; }

         protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("ORDER");
            
            base.OnModelCreating(modelBuilder);
        }
        
    }
}
