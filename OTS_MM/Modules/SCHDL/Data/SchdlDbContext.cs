using Microsoft.EntityFrameworkCore;
using Modules.SCHEDULE.Models;

namespace Modules.SCHEDULE.Data
{
    public class SchdlDbContext : DbContext
    {
         public SchdlDbContext(DbContextOptions<SchdlDbContext>opt) : base (opt)
        {
            
        }

        public DbSet<ScheduleTask> ScheduleTasks { get; set; }

         protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("SCHDL");
            
            base.OnModelCreating(modelBuilder);
        }
     
        
    }
}
