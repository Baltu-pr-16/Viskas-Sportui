using Microsoft.EntityFrameworkCore;

namespace ViskasSportui.Models;

public class ViskasSportuiDb : DbContext
{
    public ViskasSportuiDb(DbContextOptions<ViskasSportuiDb> options) : base(options)
    {
    }

    public DbSet<SportoVieta> SportoVietos { get; set; }
    public DbSet<Marsrutas> Marsrutai { get; set; }
    public DbSet<KelioMazgas> KelioMazgai { get; set; }
    public DbSet<KelioAtkarpa> KelioAtkarpos { get; set; }
    public DbSet<Naudotojas> Naudotojai { get; set; }
    public DbSet<SportoSaka> SportoSakos { get; set; }
    public DbSet<SportoPreke> SportoPrekes { get; set; }
    public DbSet<PrekesSavybe> PrekesSavybes { get; set; }
    public DbSet<InternetineParduotuve> InternetinesParduotuves { get; set; }
    public DbSet<PrekesPasiulymas> PrekesPasiulymai { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SportoPreke>()
            .HasOne(p => p.SportoSaka)
            .WithMany()
            .HasForeignKey(p => p.SportoSakaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SportoPreke>()
            .HasMany(p => p.Savybes)
            .WithOne()
            .HasForeignKey(s => s.PrekeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SportoPreke>()
            .HasMany(p => p.Pasiulymai)
            .WithOne(p => p.Preke)
            .HasForeignKey(p => p.PrekeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InternetineParduotuve>()
            .HasMany(p => p.Pasiulymai)
            .WithOne(p => p.Parduotuve)
            .HasForeignKey(p => p.ParduotuveId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
