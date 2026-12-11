using System.Globalization;
using ViskasSportui.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Skaičiai formose rašomi su tašku (pvz. 54.8905), todėl naudojama neutrali kultūra
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

builder.Services.AddControllersWithViews();

// Duomenų bazė (MySQL per Entity Framework Core)
ViskasSportuiDb.PrisijungimoEilute = builder.Configuration.GetConnectionString("ViskasSportui");
builder.Services.AddDbContext<ViskasSportuiDb>();

// Sesija: prisijungusio naudotojo id ir rolė
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

WebApplication app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseSession();

// Numatytasis maršrutas: /Valdiklis/Veiksmas/id, pradžioje atidaromas Pagrindinis langas
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=NaudotojuPaskyru}/{action=Pagrindinis}/{id?}");

app.Run();
