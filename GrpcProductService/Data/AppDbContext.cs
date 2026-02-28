using GrpcProductService.Models;
using Microsoft.EntityFrameworkCore;

namespace GrpcProductService.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Product> Products { get; set; }
    }
}
