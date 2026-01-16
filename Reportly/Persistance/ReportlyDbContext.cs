using Microsoft.EntityFrameworkCore;
using Reportly.Entities;

namespace Reportly.Persistance;

public class ReportlyDbContext : DbContext
{
    public DbSet<ApplicationUser> ApplicationUsers { get; set; }
    public DbSet<Error> Errors { get; set; }
    public DbSet<Statistic> Statistics { get; set; }
    public DbSet<Template> Templates { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<LicenceKey> LicenceKeys { get; set; }

    public ReportlyDbContext(DbContextOptions<ReportlyDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>().ToTable("ApplicationUser");
        modelBuilder.Entity<Error>().ToTable("Error");
        modelBuilder.Entity<Statistic>().ToTable("Statistic");
        modelBuilder.Entity<Template>().ToTable("Template");
        modelBuilder.Entity<Payment>().ToTable("Payment");
        modelBuilder.Entity<LicenceKey>().ToTable("LicenceKey");
    }
}
