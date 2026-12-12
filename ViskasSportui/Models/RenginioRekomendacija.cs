namespace ViskasSportui.Models;

// Vienas Renginių rekomendacijų lango įrašas: rekomenduojamas renginys,
// jo atitikimo naudotojui taškai, priežastys, kodėl jis rekomenduojamas,
// ir žemėlapių sistemos pateikta kelionė iki jo (null, jei atstumas nežinomas).
// Tai ne esybė: DB nesaugoma, sudaroma Renginių rekomendavimo valdiklyje.
public class RenginioRekomendacija
{
    public SportoRenginys Renginys { get; set; }

    public int Taskai { get; set; }

    public List<string> Priezastys { get; set; } = new List<string>();

    public KelionesDuomenys Kelione { get; set; }
}
