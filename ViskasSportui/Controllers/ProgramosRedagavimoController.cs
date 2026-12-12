using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Programos redagavimo valdiklis“ (panaudojimo atvejis „Redaguoti treniruotės programą“)
public class ProgramosRedagavimoController : TreniruociuPlanavimoControllerBase
{
    // Programos redagavimo langas
    [HttpGet]
    public IActionResult Redaguoti(int id)
    {
        using var db = new ViskasSportuiDb();
        var programa = db.TreniruociuProgramos.Find(id);
        if (programa == null) return NeraProgramos();
        ParuostiSarasus(db);
        return View(Vaizdas("ProgramosRedagavimoLangas"), programa);
    }

    [HttpPost]
    public IActionResult Redaguoti(int id,
        [Bind("Pavadinimas,Aprasymas,Pratimai,Tikslas,SunkumoLygis,TrukmeSavaitemis,TreniruociuSkaiciusPerSavaite,FkSportoSaka")]
        TreniruociuPrograma forma)
    {
        using var db = new ViskasSportuiDb();
        var programa = db.TreniruociuProgramos.Find(id);
        if (programa == null) return NeraProgramos();

        if (!TreniruociuPrograma.SunkumoLygiai.Contains(forma.SunkumoLygis))
            ModelState.AddModelError(nameof(forma.SunkumoLygis), "Neleistina sunkumo lygio reikšmė.");
        if (!db.SportoSakos.Any(s => s.Id == forma.FkSportoSaka))
            ModelState.AddModelError(nameof(forma.FkSportoSaka), "Pasirinkite esamą sporto šaką.");

        if (!ModelState.IsValid)
        {
            forma.Id = id;
            ParuostiSarasus(db);
            return View(Vaizdas("ProgramosRedagavimoLangas"), forma);
        }

        programa.Pavadinimas = forma.Pavadinimas;
        programa.Aprasymas = forma.Aprasymas;
        programa.Pratimai = forma.Pratimai;
        programa.Tikslas = forma.Tikslas;
        programa.SunkumoLygis = forma.SunkumoLygis;
        programa.TrukmeSavaitemis = forma.TrukmeSavaitemis;
        programa.TreniruociuSkaiciusPerSavaite = forma.TreniruociuSkaiciusPerSavaite;
        programa.FkSportoSaka = forma.FkSportoSaka;
        db.SaveChanges();

        return RedirectToAction(nameof(Patvirtinimas), new { id });
    }

    // Redagavimo patvirtinimo langas
    public IActionResult Patvirtinimas(int id)
    {
        using var db = new ViskasSportuiDb();
        var programa = db.TreniruociuProgramos.Find(id);
        if (programa == null) return NeraProgramos();
        return View(Vaizdas("RedagavimoPatvirtinimoLangas"), programa);
    }

    private IActionResult NeraProgramos()
    {
        TempData["Klaida"] = "Programa nerasta.";
        return RedirectToAction("Sarasas", "ProgramuPerziuros");
    }

    private void ParuostiSarasus(ViskasSportuiDb db)
    {
        ViewBag.Sakos = db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
        ViewBag.SunkumoLygiai = TreniruociuPrograma.SunkumoLygiai;
    }
}
