using SmartQueue.Api.Entities;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Api.Entities;
namespace SmartQueue.Api.Data
{
    public class AppDbContext:DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        public DbSet<Customer> Customers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Customer>().Property(c=>c.Name).IsRequired().HasMaxLength(100);
            modelBuilder.Entity<Customer>().Property(c=>c.Status).HasConversion<string>();
            modelBuilder.Entity<Customer>().HasIndex(c => new { c.Status, c.CreatedAt, c.Id });
        }
    }
}
