using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Renginių peržiūros valdiklis“ (panaudojimo atvejis „Peržiūrėti renginį“, architektūra 4.1 pav.).
// Renginiai skaitomi iš DB lentelės „sporto_renginys“, o naudotojo peržiūrėti ir
// dominantys renginiai rašomi į tarpines lenteles „naudotojo_perziureti_renginiai“
// ir „naudotojo_megstami_renginiai“ (esybė „Naudotojas“ robustiškumo diagramoje).
// Funkcija prieinama registruotam naudotojui ir administratoriui (jis taip pat registruotas naudotojas).
public class RenginiuPerziurosController : Controller
{
    private ViskasSportuiDb db;

    // DB objektą valdikliui perduoda ASP.NET (užregistruotas Program.cs)
    public RenginiuPerziurosController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // Renginių peržiūros langas: artėjančių renginių sąrašas (sekų diagramos 1–2 žingsniai).
    // Langas pats parodo, kad funkcija prieinama tik prisijungusiam naudotojui.
    public IActionResult Perziura()
    {
        ViewBag.SakuPavadinimai = SakuPavadinimai();

        List<SportoRenginys> artejantys = new List<SportoRenginys>();
        if (!Prisijunges())
        {
            ViewBag.Dominantys = new List<int>();
            return View("~/Views/SportoRenginiuPosisteme/RenginiuPerziurosLangas.cshtml", artejantys);
        }

        foreach (SportoRenginys renginys in db.SportoRenginiai.ToList())
        {
            if (!renginys.JauIvyko())
            {
                artejantys.Add(renginys);
            }
        }

        // Artimiausi renginiai rodomi pirmiausia
        artejantys.Sort((a, b) => a.PradziosData.CompareTo(b.PradziosData));

        ViewBag.Dominantys = DominanciuRenginiuId();
        return View("~/Views/SportoRenginiuPosisteme/RenginiuPerziurosLangas.cshtml", artejantys);
    }

    // 3–4. Pasirinkto renginio informacija. Jei renginys nerastas – klaidos pranešimas (10 žingsnis),
    // jei jau įvyko – langas jį pažymi „Jau įvyko“ žyma (9 žingsnis).
    // Atidarytas renginys įrašomas į naudotojo peržiūrų istoriją (ją naudoja rekomendavimas).
    public IActionResult Informacija(int id)
    {
        if (!Prisijunges())
        {
            return InformacijosLangas(null);
        }

        SportoRenginys renginys = db.SportoRenginiai.Find(id);
        if (renginys == null)
        {
            ViewBag.Klaida = "Renginio duomenų rasti nepavyko.";
            return InformacijosLangas(null);
        }

        // Peržiūra įrašoma vieną kartą: jei naudotojas renginį jau žiūrėjo, įrašas jau yra
        int naudotojoId = NaudotojoId();
        if (db.NaudotojoPerziuretiRenginiai.Find(renginys.Id, naudotojoId) == null)
        {
            NaudotojoPerziuretasRenginys perziura = new NaudotojoPerziuretasRenginys();
            perziura.FkSportoRenginys = renginys.Id;
            perziura.FkNaudotojas = naudotojoId;
            db.NaudotojoPerziuretiRenginiai.Add(perziura);
            db.SaveChanges();
        }

        return InformacijosLangas(renginys);
    }

    // 6–8. Renginio pažymėjimas kaip dominančio: pridedamas į naudotojo favoritus ir grąžinamas pranešimas
    [HttpPost]
    public IActionResult PazymetiDominanti(int id)
    {
        if (!Prisijunges())
        {
            return InformacijosLangas(null);
        }

        SportoRenginys renginys = db.SportoRenginiai.Find(id);
        if (renginys == null)
        {
            ViewBag.Klaida = "Renginio duomenų rasti nepavyko.";
            return InformacijosLangas(null);
        }

        int naudotojoId = NaudotojoId();
        if (renginys.JauIvyko())
        {
            ViewBag.Klaida = "Įvykusio renginio pažymėti kaip dominančio negalima.";
        }
        else if (db.NaudotojoMegstamiRenginiai.Find(renginys.Id, naudotojoId) != null)
        {
            ViewBag.Sekme = "Renginys jau pažymėtas kaip dominantis.";
        }
        else
        {
            NaudotojoMegstamasRenginys megstamas = new NaudotojoMegstamasRenginys();
            megstamas.FkSportoRenginys = renginys.Id;
            megstamas.FkNaudotojas = naudotojoId;
            db.NaudotojoMegstamiRenginiai.Add(megstamas);
            db.SaveChanges();
            ViewBag.Sekme = "Renginys pažymėtas kaip dominantis. Panašūs renginiai bus rekomenduojami dažniau.";
        }

        return InformacijosLangas(renginys);
    }

    // ---------- Pagalbiniai metodai ----------

    // Renginio informacijos langas: renginys, jo sporto šaka ir ar naudotojas jį pažymėjęs kaip dominantį
    private IActionResult InformacijosLangas(SportoRenginys renginys)
    {
        if (renginys != null)
        {
            SportoSaka saka = db.SportoSakos.Find(renginys.FkSportoSaka);
            if (saka != null)
            {
                ViewBag.SakosPavadinimas = saka.Pavadinimas;
            }
            ViewBag.Dominantis = db.NaudotojoMegstamiRenginiai.Find(renginys.Id, NaudotojoId()) != null;
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginioInformacijosLangas.cshtml", renginys);
    }

    // Renginių, kuriuos prisijungęs naudotojas pažymėjo kaip dominančius, id
    private List<int> DominanciuRenginiuId()
    {
        int naudotojoId = NaudotojoId();
        List<int> dominantys = new List<int>();
        foreach (NaudotojoMegstamasRenginys megstamas in db.NaudotojoMegstamiRenginiai.Where(m => m.FkNaudotojas == naudotojoId).ToList())
        {
            dominantys.Add(megstamas.FkSportoRenginys);
        }
        return dominantys;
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

    // Registruotas naudotojas arba administratorius (sesijoje yra rolė)
    private bool Prisijunges()
    {
        return HttpContext.Session.GetString("Role") != null;
    }

    // Prisijungusio naudotojo id iš sesijos (įrašomas prisijungiant)
    private int NaudotojoId()
    {
        return HttpContext.Session.GetInt32("NaudotojoId") ?? 0;
    }
}
