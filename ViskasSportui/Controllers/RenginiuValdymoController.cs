using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Storage;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Renginių valdymo valdiklis“ (panaudojimo atvejai „Paskelbti renginį“, „Redaguoti renginį“,
// „Šalinti sporto renginį“, architektūra 4.1 pav.).
// Duomenys skaitomi ir rašomi į DB lentelę „sporto_renginys“. Funkcijos prieinamos tik administratoriui.
public class RenginiuValdymoController : Controller
{
    private ViskasSportuiDb db;

    // DB objektą valdikliui perduoda ASP.NET (užregistruotas Program.cs)
    public RenginiuValdymoController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // Renginių valdymo langas: visų renginių sąrašas redagavimui ir šalinimui.
    // Langas pats parodo, kad funkcija prieinama tik administratoriui.
    public IActionResult Valdymas()
    {
        return ValdymoLangas();
    }

    // Šalinimas, kai šalinimo patvirtinimo lange paspaudžiamas „Patvirtinti šalinimą“.
    // Rezultatas parodomas renginių valdymo lange.
    [HttpPost]
    public IActionResult Salinti(List<int> pazymeti)
    {
        // Šalinti gali tik administratorius. Kitiems langas parodo, kad funkcija neprieinama.
        if (!Administratorius())
        {
            return ValdymoLangas();
        }

        if (pazymeti == null || pazymeti.Count == 0)
        {
            ViewBag.Klaida = "Nepažymėtas nė vienas renginys.";
            return ValdymoLangas();
        }

        // Šalinama vienoje transakcijoje: jei kas nors nepavyksta, nepašalinamas nė vienas renginys
        using (IDbContextTransaction transakcija = db.Database.BeginTransaction())
        {
            try
            {
                int pasalinta = 0;
                foreach (int id in pazymeti)
                {
                    SportoRenginys renginys = db.SportoRenginiai.Find(id);
                    if (renginys == null)
                    {
                        continue;
                    }

                    // Pirmiausia pašalinami naudotojų ryšiai su renginiu (dominantys ir peržiūrėti renginiai),
                    // nes DB neleidžia pašalinti renginio, į kurį dar rodo kitų lentelių įrašai
                    foreach (NaudotojoMegstamasRenginys megstamas in db.NaudotojoMegstamiRenginiai.Where(m => m.FkSportoRenginys == id).ToList())
                    {
                        db.NaudotojoMegstamiRenginiai.Remove(megstamas);
                    }
                    foreach (NaudotojoPerziuretasRenginys perziura in db.NaudotojoPerziuretiRenginiai.Where(p => p.FkSportoRenginys == id).ToList())
                    {
                        db.NaudotojoPerziuretiRenginiai.Remove(perziura);
                    }
                    db.SaveChanges();

                    db.SportoRenginiai.Remove(renginys);
                    db.SaveChanges();
                    pasalinta = pasalinta + 1;
                }

                transakcija.Commit();
                ViewBag.Sekme = "Sėkmingai pašalinta renginių: " + pasalinta + ".";
            }
            catch (Exception)
            {
                transakcija.Rollback();
                db.ChangeTracker.Clear();
                ViewBag.Klaida = "Renginių pašalinti nepavyko.";
            }
        }

        return ValdymoLangas();
    }

    // Renginio duomenų įvedimo langas.
    // Langas pats parodo, kad funkcija prieinama tik administratoriui.
    public IActionResult Ivesti()
    {
        SportoRenginys naujas = new SportoRenginys();
        naujas.PradziosData = DateTime.Today;
        naujas.PabaigosData = DateTime.Today;
        return IvedimoLangas(naujas);
    }

    [HttpPost]
    public IActionResult Ivesti(SportoRenginys renginys)
    {
        // Įvesti gali tik administratorius. Kitiems langas parodo, kad funkcija neprieinama.
        if (!Administratorius())
        {
            return IvedimoLangas(renginys);
        }

        // Tikrinami įvesti duomenys
        string klaida = TikrintiDuomenis(renginys, true);
        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
            return IvedimoLangas(renginys);
        }

        // Išsaugomas naujas renginys.
        // Id = 0 reiškia „naujas įrašas“: tikrą id suteiks DB (AUTO_INCREMENT).
        renginys.Id = 0;
        renginys.Pavadinimas = renginys.Pavadinimas.Trim();
        renginys.Vieta = renginys.Vieta.Trim();
        renginys.Aprasymas = renginys.Aprasymas.Trim();
        db.SportoRenginiai.Add(renginys);
        db.SaveChanges();
        ViewBag.Sekme = "Sporto renginys „" + renginys.Pavadinimas + "“ sėkmingai paskelbtas.";

        // Forma išvaloma kitam renginiui įvesti
        ModelState.Clear();
        SportoRenginys naujas = new SportoRenginys();
        naujas.PradziosData = DateTime.Today;
        naujas.PabaigosData = DateTime.Today;
        return IvedimoLangas(naujas);
    }

    // Renginio redagavimo langas su esamais duomenimis
    public IActionResult Redaguoti(int id)
    {
        SportoRenginys renginys = db.SportoRenginiai.Find(id);
        if (renginys == null)
        {
            ViewBag.Klaida = "Renginio duomenų rasti nepavyko.";
        }
        return RedagavimoLangas(renginys);
    }

    // Išsaugoma, kai redagavimo patvirtinimo lange paspaudžiamas „Patvirtinti“
    [HttpPost]
    public IActionResult Redaguoti(SportoRenginys renginys)
    {
        // Redaguoti gali tik administratorius. Kitiems langas parodo, kad funkcija neprieinama.
        if (!Administratorius())
        {
            return RedagavimoLangas(renginys);
        }

        // Randamas redaguojamas renginys ir tikrinami pakeisti duomenys
        SportoRenginys esamas = db.SportoRenginiai.Find(renginys.Id);
        if (esamas == null)
        {
            ViewBag.Klaida = "Renginio duomenų rasti nepavyko.";
            return RedagavimoLangas(null);
        }

        string klaida = TikrintiDuomenis(renginys, false);
        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
            return RedagavimoLangas(renginys);
        }

        // Išsaugomi renginio pakeitimai
        esamas.Pavadinimas = renginys.Pavadinimas.Trim();
        esamas.FkSportoSaka = renginys.FkSportoSaka;
        esamas.PradziosData = renginys.PradziosData;
        esamas.PabaigosData = renginys.PabaigosData;
        esamas.Vieta = renginys.Vieta.Trim();
        esamas.Aprasymas = renginys.Aprasymas.Trim();
        db.SaveChanges();
        ViewBag.Sekme = "Sporto renginys sėkmingai paredaguotas.";

        return RedagavimoLangas(esamas);
    }

    // ---------- Pagalbiniai metodai ----------

    private IActionResult ValdymoLangas()
    {
        List<SportoRenginys> renginiai = db.SportoRenginiai.ToList();
        renginiai.Sort((a, b) => a.PradziosData.CompareTo(b.PradziosData));
        ViewBag.SakuPavadinimai = SakuPavadinimai();
        return View("~/Views/SportoRenginiuPosisteme/RenginiuValdymoLangas.cshtml", renginiai);
    }

    // Įvedimo ir redagavimo langų formoje sporto šaka pasirenkama iš sąrašo
    private IActionResult IvedimoLangas(SportoRenginys renginys)
    {
        ViewBag.Sakos = db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
        return View("~/Views/SportoRenginiuPosisteme/RenginioDuomenuIvedimoLangas.cshtml", renginys);
    }

    private IActionResult RedagavimoLangas(SportoRenginys renginys)
    {
        ViewBag.Sakos = db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
        return View("~/Views/SportoRenginiuPosisteme/RenginioRedagavimoLangas.cshtml", renginys);
    }

    // Tikrina renginio duomenis pagal DB lentelės „sporto_renginys“ apribojimus.
    // naujas = true, kai renginys paskelbiamas (tada jo pradžia negali būti praeityje).
    // Grąžina klaidos pranešimą arba null, jei duomenys teisingi.
    private string TikrintiDuomenis(SportoRenginys renginys, bool naujas)
    {
        // Kai ASP.NET iš formos užpildo SportoRenginys objektą ir datos nepavyksta
        // paversti DateTime (laukas tuščias), klaidą jis įrašo į ModelState
        if (!ModelState.IsValid)
        {
            return "Duomenys neteisingi: nurodykite renginio pradžios ir pabaigos datas.";
        }
        if (string.IsNullOrWhiteSpace(renginys.Pavadinimas) || string.IsNullOrWhiteSpace(renginys.Vieta)
            || string.IsNullOrWhiteSpace(renginys.Aprasymas))
        {
            return "Duomenys neteisingi: įveskite pavadinimą, vietą ir aprašymą.";
        }
        if (db.SportoSakos.Find(renginys.FkSportoSaka) == null)
        {
            return "Duomenys neteisingi: pasirinkite sporto šaką.";
        }
        if (renginys.Pavadinimas.Trim().Length > 150 || renginys.Vieta.Trim().Length > 255)
        {
            return "Duomenys neteisingi: pavadinimas gali būti iki 150, vieta – iki 255 simbolių.";
        }
        if (renginys.PabaigosData < renginys.PradziosData)
        {
            return "Duomenys neteisingi: pabaigos data negali būti ankstesnė už pradžios datą.";
        }
        if (naujas && renginys.PradziosData.Date < DateTime.Today)
        {
            return "Duomenys neteisingi: paskelbiamo renginio pradžios data negali būti praeityje.";
        }
        return null;
    }

    // Sporto šakų pavadinimai pagal id, kad sąraše būtų rodomas šakos pavadinimas, o ne numeris
    private Dictionary<int, string> SakuPavadinimai()
    {
        Dictionary<int, string> pavadinimai = new Dictionary<int, string>();
        foreach (SportoSaka saka in db.SportoSakos.ToList())
        {
            pavadinimai[saka.Id] = saka.Pavadinimas;
        }
        return pavadinimai;
    }

    private bool Administratorius()
    {
        return HttpContext.Session.GetString("Role") == "Administratorius";
    }
}
