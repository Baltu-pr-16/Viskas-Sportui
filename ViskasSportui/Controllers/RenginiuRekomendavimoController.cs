using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Renginių rekomendavimo valdiklis“ (4.1 pav.)
public class RenginiuRekomendavimoController : Controller
{
    // Renginių rekomendacijų langas.
    // zemelapiai = "nepasiekiama" leidžia parodyti atvejį, kai žemėlapių sistema neatsako.
    public IActionResult Rekomendacijos(string zemelapiai)
    {
        if (HttpContext.Session.GetString("Role") != "Registruotas")
        {
            return View("~/Views/SportoRenginiuPosisteme/RenginiuRekomendacijuLangas.cshtml", new List<RenginioRekomendacija>());
        }

        bool sistemaPasiekiama = zemelapiai != "nepasiekiama";

        // Atrenkami artėjantys renginiai pagal naudotojo nustatymus ir peržiūros istoriją
        List<RenginioRekomendacija> rekomendacijos = new List<RenginioRekomendacija>();
        foreach (SportoRenginys renginys in RenginiuDemoDuomenys.SportoRenginiai)
        {
            bool megstamaSaka = RenginiuDemoDuomenys.NaudotojoMegstamosSakos.Contains(renginys.SportoSaka);
            bool perziuretas = RenginiuDemoDuomenys.NaudotojoPerziuretiRenginiai.Contains(renginys.Id);

            if (!renginys.JauIvyko() && (megstamaSaka || perziuretas))
            {
                rekomendacijos.Add(new RenginioRekomendacija
                {
                    Renginys = renginys,
                    Kelione = ZemelapiuSistemosSasaja.UzklaustiAtstumo(
                        RenginiuDemoDuomenys.NaudotojoVieta, renginys.Vieta, sistemaPasiekiama)
                });
            }
        }

        // Surikiuojama pagal atitikimą: kai žinomi atstumai – artimiausi pirmi, kitaip – pagal datą
        if (sistemaPasiekiama)
        {
            rekomendacijos.Sort((a, b) => Atstumas(a).CompareTo(Atstumas(b)));
        }
        else
        {
            rekomendacijos.Sort((a, b) => a.Renginys.PradziosData.CompareTo(b.Renginys.PradziosData));
        }

        ViewBag.SistemaPasiekiama = sistemaPasiekiama;
        return View("~/Views/SportoRenginiuPosisteme/RenginiuRekomendacijuLangas.cshtml", rekomendacijos);
    }

    private static double Atstumas(RenginioRekomendacija rekomendacija)
    {
        if (rekomendacija.Kelione == null)
        {
            return double.MaxValue;
        }
        return rekomendacija.Kelione.AtstumasKm;
    }
}
