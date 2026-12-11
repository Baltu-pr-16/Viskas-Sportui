using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Renginių peržiūros valdiklis“ (4.1 pav.)
// Prototipe duomenys tik rodomi: niekas neišsaugoma ir nešalinama.
public class RenginiuPerziurosController : Controller
{
    // Renginių peržiūros langas: artėjančių renginių sąrašas
    public IActionResult Perziura()
    {
        List<SportoRenginys> artejantys = new List<SportoRenginys>();
        foreach (SportoRenginys renginys in RenginiuDemoDuomenys.SportoRenginiai)
        {
            if (!renginys.JauIvyko())
            {
                artejantys.Add(renginys);
            }
        }
        artejantys.Sort((a, b) => a.PradziosData.CompareTo(b.PradziosData));
        return View("~/Views/SportoRenginiuPosisteme/RenginiuPerziurosLangas.cshtml", artejantys);
    }

    // Renginio informacijos langas
    public IActionResult Informacija(int id)
    {
        SportoRenginys renginys = RastiRengini(id);
        if (renginys == null)
        {
            ViewBag.Klaida = "Renginys nerastas.";
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginioInformacijosLangas.cshtml", renginys);
    }

    // Renginio pažymėjimas kaip dominančio (pridedamas į naudotojo favoritus)
    [HttpPost]
    public IActionResult PazymetiDominanti(int id)
    {
        SportoRenginys renginys = RastiRengini(id);

        if (HttpContext.Session.GetString("Role") != "Registruotas")
        {
            ViewBag.Klaida = "Funkcija prieinama tik registruotam naudotojui.";
        }
        else if (renginys != null)
        {
            ViewBag.Sekme = "Renginys pridėtas į jūsų favoritus.";
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginioInformacijosLangas.cshtml", renginys);
    }

    private SportoRenginys RastiRengini(int id)
    {
        foreach (SportoRenginys renginys in RenginiuDemoDuomenys.SportoRenginiai)
        {
            if (renginys.Id == id)
            {
                return renginys;
            }
        }
        return null;
    }
}
