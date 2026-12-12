using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Programų peržiūros valdiklis“ – seka „Treniruočių programų peržiūra“
public class ProgramuPerziurosController : TreniruociuPlanavimoControllerBase
{
    // Senas veiksmo pavadinimas (iš ankstesnių maketų): nukreipia į naują sąrašą, kad senos nuorodos neduotų 404
    public IActionResult Perziura() => RedirectToAction(nameof(Sarasas));

    // 1–4: programų sąrašas; opt [naudotojas nori filtruoti] – pagal tikslą, sunkumo lygį, sporto šaką
    public IActionResult Sarasas(string? tikslas, string? sunkumas, int? sakaId)
    {
        using var db = new ViskasSportuiDb();
        var programos = db.TreniruociuProgramos.Include(p => p.SportoSaka).AsQueryable();
        if (!string.IsNullOrWhiteSpace(tikslas))
            programos = programos.Where(p => p.Tikslas.Contains(tikslas.Trim()));
        if (!string.IsNullOrWhiteSpace(sunkumas))
            programos = programos.Where(p => p.SunkumoLygis == sunkumas);
        if (sakaId != null)
            programos = programos.Where(p => p.FkSportoSaka == sakaId);

        ViewBag.Sakos = db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
        ViewBag.SunkumoLygiai = TreniruociuPrograma.SunkumoLygiai;
        ViewBag.Tikslas = tikslas;
        ViewBag.Sunkumas = sunkumas;
        ViewBag.PasirinktaSaka = sakaId;
        return View(Vaizdas("ProgramuSarasoLangas"), programos.OrderBy(p => p.Pavadinimas).ToList());
    }

    // 5–8: pasirinkta programa; [programa rasta] → informacija, [programa nerasta] → pranešimas
    public IActionResult Informacija(int id)
    {
        using var db = new ViskasSportuiDb();
        var programa = db.TreniruociuProgramos.Include(p => p.SportoSaka).FirstOrDefault(p => p.Id == id);
        if (programa == null)
        {
            TempData["Klaida"] = "Programa nerasta.";
            return RedirectToAction(nameof(Sarasas));
        }
        return View(Vaizdas("ProgramosInformacijosLangas"), programa);
    }
}