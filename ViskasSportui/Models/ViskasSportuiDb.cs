using Microsoft.EntityFrameworkCore;

namespace ViskasSportui.Models;

// Techninė Entity Framework Core klasė: per ją valdikliai skaito ir rašo duomenis į MySQL.
// Lentelės sukuriamos ne čia, o skriptu Duomenu_baze/script.ddl.
public class ViskasSportuiDb : DbContext
{
    // Prisijungimo prie DB eilutė, nustatoma Program.cs iš appsettings.json
    public static string PrisijungimoEilute = "";

    public DbSet<SportoVieta> SportoVietos { get; set; }
    public DbSet<Marsrutas> Marsrutai { get; set; }
    public DbSet<KelioMazgas> KelioMazgai { get; set; }
    public DbSet<KelioAtkarpa> KelioAtkarpos { get; set; }
    public DbSet<Naudotojas> Naudotojai { get; set; }

    // Sporto šakos – bendros renginių, treniruočių planavimo ir sporto prekių posistemėms
    public DbSet<SportoSaka> SportoSakos { get; set; }

    // Treniruočių planavimo posistemė
    public DbSet<TreniruociuPrograma> TreniruociuProgramos { get; set; }
    public DbSet<Treniruote> Treniruotes { get; set; }

    // Sporto renginių posistemė
    public DbSet<SportoRenginys> SportoRenginiai { get; set; }
    public DbSet<NaudotojoMegstamasRenginys> NaudotojoMegstamiRenginiai { get; set; }
    public DbSet<NaudotojoPerziuretasRenginys> NaudotojoPerziuretiRenginiai { get; set; }
    public DbSet<NaudotojoMegstamaSportoSaka> NaudotojoMegstamosSportoSakos { get; set; }

    // Sporto prekių ir kainų palyginimo posistemė
    public DbSet<SportoPreke> SportoPrekes { get; set; }
    public DbSet<PrekesSavybe> PrekesSavybes { get; set; }
    public DbSet<InternetineParduotuve> InternetinesParduotuves { get; set; }
    public DbSet<PrekesPasiulymas> PrekesPasiulymai { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // XAMPP MySQL serveris yra MariaDB 10.4
        optionsBuilder.UseMySql(PrisijungimoEilute, new MariaDbServerVersion(new Version(10, 4, 32)));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Sporto prekių posistemės ryšiai (DB schema): priklauso_preke, turi_savybe, turi_pasiulyma, pateikia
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
