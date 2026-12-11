using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers
{
    // „Sporto prekių ir pasiūlymų valdiklis“ (4.1 pav.)
    public class SportoPrekiuIrPasiulymuController : Controller
    {
        // GET: Rodyti pasiūlymų paieškos formą su užpildyta prekės informacija
        public IActionResult PrekesPasiulymoPaieskosForma(int? id)
        {
            var preke = new SportoPreke();

            if (id.HasValue)
            {
                var rastaPreke = DemoDuomenys.SportoPrekes.FirstOrDefault(p => p.Id == id.Value);
                if (rastaPreke != null)
                {
                    preke = rastaPreke;
                }
            }

            ViewBag.Kategorijos = DemoDuomenys.PrekiuKategorijos;
            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/PrekesPasirinkimoFormosLangas.cshtml", preke);
        }

        // POST: Paleisti atrinkimą ir atidaryti pasiūlymų sąrašą
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VykdytiPasiulymuPaieska(SportoPreke preke)
        {
            // Imituojamas pasiūlymų atrinkimas iš internetinių parduotuvių
            var pasiulytosPrekes = DemoDuomenys.Pasiulymai;

            ViewBag.IeskotaPreke = preke;
            ViewBag.Parduotuves = DemoDuomenys.Parduotuves;

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/PasiulymuSurinkimoIrPalyginimoLangas.cshtml", pasiulytosPrekes);
        }

        // GET: Tiesioginis pasiūlymų peržiūros langas
        public IActionResult Pasiulymai()
        {
            ViewBag.Parduotuves = DemoDuomenys.Parduotuves;
            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/PasiulymuSurinkimoIrPalyginimoLangas.cshtml", DemoDuomenys.Pasiulymai);
        }
    }
}
