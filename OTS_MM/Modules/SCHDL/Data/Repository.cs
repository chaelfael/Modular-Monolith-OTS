using System;
using System.Collections.Generic;
using System.Linq;

using Modules.SCHEDULE.Data;
using OTS_SCHEDULE.Data;

namespace ModulesSCHEDULE.Data
{
    public class Repository : IRepository
    {
        private readonly SchdlDbContext _context;

        // Inject your specific DbContext here
        public Repository(SchdlDbContext context)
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