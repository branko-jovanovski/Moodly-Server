using Microsoft.EntityFrameworkCore;
using Moodly.Models;

namespace Moodly.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Tabela u bazi koja čuva sve sesije testiranja koje profesor otvori:
        public DbSet<TestSession> TestSessions { get; set; }

        // Tabela u bazi koja čuva sve studente kojima je potvrđeno prisustvo i otključan test:
        public DbSet<StudentTestAccess> StudentTestAccesses { get; set; }
    }
}