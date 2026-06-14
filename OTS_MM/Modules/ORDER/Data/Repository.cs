using System;
using System.Collections.Generic;
using System.Linq;
using Modules.ORDER.Models;

namespace Modules.ORDER.Data
{
    public class Repository : IRepository
    {
        private readonly OrderDbContext _context;

        // Inject your specific DbContext here
        public Repository(OrderDbContext context)
        {
            _context = context;
        }

        public bool SaveChanges()
        {
            return (_context.SaveChanges() >= 0);
        }

        // --- EVENTS ---
    
   

      
    }
}