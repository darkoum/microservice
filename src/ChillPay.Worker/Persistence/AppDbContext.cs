using ChillPay.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChillPay.Infrastructure.Persistence;

// DbContext ตัวเดียวที่ Internal, BankInterface, Worker ใช้ร่วมกัน
// (คนละ process, คนละ container แต่ schema/entity ต้องตรงกันเป๊ะ)
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
