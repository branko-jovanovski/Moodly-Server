using Microsoft.EntityFrameworkCore;
using Moodly.Models;

namespace Moodly.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Student> Students { get; set; }
        public DbSet<TestSession> TestSessions { get; set; }
        public DbSet<StudentTestAccess> StudentTestAccesses { get; set; }
    }
}