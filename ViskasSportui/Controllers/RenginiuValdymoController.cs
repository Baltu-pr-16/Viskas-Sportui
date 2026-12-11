using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Renginių valdymo valdiklis“ (4.1 pav.)
// Prototipe duomenys tik rodomi: niekas neišsaugoma ir nešalinama.
public class RenginiuValdymoController : Controller
{
    // Renginių valdymo langas: visų renginių sąrašas redagavimui ir šalinimui
    public IActionResult Valdymas()
    {
        return View("~/Views/SportoRenginiuPosisteme/RenginiuValdymoLangas.cshtml", RenginiuDemoDuomenys.SportoRenginiai);
    }

    // Šalinimas, kai šalinimo patvirtinimo lange paspaudžiamas „Patvirtinti“
    [HttpPost]
    public IActionResult Salinti(List<int> pazymeti)
    {
        if (HttpContext.Session.GetString("Role") != "Administratorius")
        {
            ViewBag.Klaida = "Funkcija prieinama tik administratoriui.";
        }
        else if (pazymeti == null || pazymeti.Count == 0)
        {
            ViewBag.Klaida = "Nepažymėtas nė vienas renginys.";
        }
        else
        {
            ViewBag.Sekme = "Sėkmingai pašalinta renginių: " + pazymeti.Count + ".";
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginiuValdymoLangas.cshtml", RenginiuDemoDuomenys.SportoRenginiai);
    }

    // Renginio duomenų įvedimo langas
    public IActionResult Ivesti()
    {
        SportoRenginys naujas = new SportoRenginys();
        naujas.PradziosData = DateTime.Today;
        naujas.PabaigosData = DateTime.Today;
        return View("~/Views/SportoRenginiuPosisteme/RenginioDuomenuIvedimoLangas.cshtml", naujas);
    }

    [HttpPost]
    public IActionResult Ivesti(SportoRenginys renginys)
    {
        if (HttpContext.Session.GetString("Role") != "Administratorius")
        {
            return View("~/Views/SportoRenginiuPosisteme/RenginioDuomenuIvedimoLangas.cshtml", renginys);
        }

        string klaida = TikrintiDuomenis(renginys);
        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
        }
        else
        {
            ViewBag.Sekme = "Sporto renginys sėkmingai įvestas.";
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginioDuomenuIvedimoLangas.cshtml", renginys);
    }

    // Renginio redagavimo langas
    public IActionResult Redaguoti(int id)
    {
        SportoRenginys renginys = RastiRengini(id);
        if (renginys == null)
        {
            ViewBag.Klaida = "Renginio duomenų rasti nepavyko.";
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginioRedagavimoLangas.cshtml", renginys);
    }

    // Išsaugoma, kai redagavimo patvirtinimo lange paspaudžiamas „Patvirtinti“
    [HttpPost]
    public IActionResult Redaguoti(SportoRenginys renginys)
    {
        if (HttpContext.Session.GetString("Role") != "Administratorius")
        {
            return View("~/Views/SportoRenginiuPosisteme/RenginioRedagavimoLangas.cshtml", renginys);
        }

        string klaida = TikrintiDuomenis(renginys);
        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
        }
        else
        {
            ViewBag.Sekme = "Sporto renginys sėkmingai paredaguotas.";
        }
        return View("~/Views/SportoRenginiuPosisteme/RenginioRedagavimoLangas.cshtml", renginys);
    }

    // ---------- Pagalbiniai metodai ----------

    // Grąžina klaidos pranešimą arba null, jei duomenys teisingi
    private string TikrintiDuomenis(SportoRenginys renginys)
    {
        if (string.IsNullOrWhiteSpace(renginys.Pavadinimas) || string.IsNullOrWhiteSpace(renginys.SportoSaka))
        {
            return "Duomenys neteisingi: įveskite pavadinimą ir pasirinkite sporto šaką.";
        }
        if (renginys.PabaigosData < renginys.PradziosData)
        {
            return "Duomenys neteisingi: pabaigos data negali būti ankstesnė už pradžios datą.";
        }
        return null;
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
