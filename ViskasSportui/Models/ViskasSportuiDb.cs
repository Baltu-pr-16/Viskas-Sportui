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

  public DbSet<TreniruociuPrograma> TreniruociuProgramos { get; set; }
public DbSet<Treniruote> Treniruotes { get; set; }
public DbSet<SportoSaka> SportoSakos { get; set; }

    // Sporto renginių posistemė (sporto šakos – bendros su treniruočių planavimu, apibrėžtos aukščiau)
    public DbSet<SportoRenginys> SportoRenginiai { get; set; }
    public DbSet<NaudotojoMegstamasRenginys> NaudotojoMegstamiRenginiai { get; set; }
    public DbSet<NaudotojoPerziuretasRenginys> NaudotojoPerziuretiRenginiai { get; set; }
    public DbSet<NaudotojoMegstamaSportoSaka> NaudotojoMegstamosSportoSakos { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // XAMPP MySQL serveris yra MariaDB 10.4
        optionsBuilder.UseMySql(PrisijungimoEilute, new MariaDbServerVersion(new Version(10, 4, 32)));
    }
}
