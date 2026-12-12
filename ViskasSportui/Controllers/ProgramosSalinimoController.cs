using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Programos šalinimo valdiklis“ (panaudojimo atvejis „Šalinti treniruotės programą“)
public class ProgramosSalinimoController : TreniruociuPlanavimoControllerBase
{
    // Šalinimo patvirtinimo langas
    [HttpGet]
    public IActionResult Salinti(int id)
    {
        using var db = new ViskasSportuiDb();
        var programa = db.TreniruociuProgramos.Find(id);
        if (programa == null) return NeraProgramos();
        ViewBag.SusijusiuTreniruociu = db.Treniruotes.Count(t => t.FkTreniruociuPrograma == id);
        return View(Vaizdas("SalinimoPatvirtinimoLangas"), programa);
    }

    // Programa pašalinama; su ja susietos treniruotės lieka, tik atsiejamos (fk_treniruociu_programa neprivalomas)
    [HttpPost, ActionName("Salinti")]
    public IActionResult SalintiPatvirtinus(int id)
    {
        using var db = new ViskasSportuiDb();
        var programa = db.TreniruociuProgramos.Find(id);
        if (programa == null) return NeraProgramos();

        foreach (var t in db.Treniruotes.Where(t => t.FkTreniruociuPrograma == id))
            t.FkTreniruociuPrograma = null;

        db.TreniruociuProgramos.Remove(programa);
        db.SaveChanges(); // viena transakcija

        TempData["Pranesimas"] = $"Programa „{programa.Pavadinimas}“ sėkmingai pašalinta.";
        return RedirectToAction("Sarasas", "ProgramuPerziuros");
    }

    private IActionResult NeraProgramos()
    {
        TempData["Klaida"] = "Programa nerasta.";
        return RedirectToAction("Sarasas", "ProgramuPerziuros");
    }
}
