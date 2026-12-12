using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ViskasSportui.Models;
using ViskasSportui.Services;

namespace ViskasSportui.Controllers
{
    // „Sporto prekių ir pasiūlymų valdiklis“ (robustiškumo diagrama „Surinkti pasiūlymus ir palyginti“).
    // Valdo Prekės pasirinkimo formos langą ir Pasiūlymų surinkimo ir palyginimo langą,
    // skaito esybę „Sporto prekė“, skaito ir rašo esybę „Prekės pasiūlymas“,
    // pasiūlymus gauna per Internetinės parduotuvės sistemos sąsają.
    public class SportoPrekiuIrPasiulymuController : Controller
    {
        private const string FormosLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/PrekesPasirinkimoFormosLangas.cshtml";
        private const string PalyginimoLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/PasiulymuSurinkimoIrPalyginimoLangas.cshtml";

        private readonly InternetinesParduotuvesSistemosSasaja parduotuviuSasaja;
        private readonly ViskasSportuiDb db;

        public SportoPrekiuIrPasiulymuController(
            InternetinesParduotuvesSistemosSasaja parduotuviuSasaja,
            ViskasSportuiDb db)
        {
            this.parduotuviuSasaja = parduotuviuSasaja;
            this.db = db;
        }

        // Prekės pasirinkimo formos langas. Jei atidaryta iš prekių sąrašo, prekė jau pažymėta (id).
        [HttpGet]
        public IActionResult PrekesPasiulymoPaieskosForma(int id)
        {
            PasiulymuPaieskosUzklausosViewModel kriterijai = new PasiulymuPaieskosUzklausosViewModel { PrekeId = id };
            ViewBag.Prekes = KatalogoPrekes();
            return View(FormosLangas, kriterijai);
        }

        // Pasiūlymų surinkimas ir palyginimas pagal pasirinktus kriterijus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VykdytiPasiulymuPaieska(
            PasiulymuPaieskosUzklausosViewModel kriterijai,
            CancellationToken cancellationToken)
        {
            SportoPreke preke = null;
            if (ModelState.IsValid)
            {
                preke = db.SportoPrekes.Include(p => p.SportoSaka).FirstOrDefault(p => p.Id == kriterijai.PrekeId);
                if (preke == null)
                {
                    ModelState.AddModelError(nameof(kriterijai.PrekeId), "Pasirinkta sporto prekė nerasta.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Prekes = KatalogoPrekes();
                return View(FormosLangas, kriterijai);
            }

            // Pasiūlymai surenkami iš internetinių parduotuvių ir įrašomi į DB
            List<PasiulymoRezultatas> surinkti = await parduotuviuSasaja.SurinktiPasiulymusAsync(preke, cancellationToken);
            if (surinkti.Count > 0)
            {
                IssaugotiPasiulymus(preke.Id, surinkti);
            }
            else
            {
                ViewBag.Klaida = "Naujų pasiūlymų iš internetinių parduotuvių surinkti nepavyko. Rodomi anksčiau išsaugoti pasiūlymai.";
            }

            // Palyginimui imami prekės pasiūlymai iš DB ir pritaikomi kriterijai
            IEnumerable<PrekesPasiulymas> pasiulymai = db.PrekesPasiulymai
                .Include(p => p.Parduotuve)
                .Where(p => p.PrekeId == preke.Id)
                .ToList();

            if (kriterijai.TikPrieinamos)
            {
                pasiulymai = pasiulymai.Where(p => p.Prieinama);
            }

            if (kriterijai.DidziausiaKaina.HasValue)
            {
                pasiulymai = pasiulymai.Where(p => p.Kaina <= kriterijai.DidziausiaKaina.Value);
            }

            if (kriterijai.Rikiavimas == "mazejanciai")
            {
                pasiulymai = pasiulymai.OrderByDescending(p => p.Kaina);
            }
            else
            {
                pasiulymai = pasiulymai.OrderBy(p => p.Kaina);
            }

            PasiulymuPalyginimoViewModel modelis = new PasiulymuPalyginimoViewModel
            {
                Preke = preke,
                Kriterijai = kriterijai,
                Pasiulymai = pasiulymai.ToList()
            };
            return View(PalyginimoLangas, modelis);
        }

        [HttpGet]
        public IActionResult Pasiulymai()
        {
            return RedirectToAction(nameof(PrekesPasiulymoPaieskosForma));
        }

        // Katalogo prekės pasirinkimo sąrašui, sugrupuotos pagal sporto šaką
        private List<SportoPreke> KatalogoPrekes()
        {
            return db.SportoPrekes
                .Include(p => p.SportoSaka)
                .OrderBy(p => p.SportoSaka.Pavadinimas)
                .ThenBy(p => p.Pavadinimas)
                .ToList();
        }

        // Įrašo surinktus pasiūlymus į lentelę „prekes_pasiulymas“.
        // Kiekvienai parduotuvei prekė turi vieną pasiūlymą: esamas atnaujinamas, naujas pridedamas.
        // Dar nežinoma parduotuvė įrašoma į lentelę „internetine_parduotuve“.
        private void IssaugotiPasiulymus(int prekeId, List<PasiulymoRezultatas> surinkti)
        {
            List<InternetineParduotuve> parduotuves = db.InternetinesParduotuves.ToList();
            List<PrekesPasiulymas> esami = db.PrekesPasiulymai.Where(p => p.PrekeId == prekeId).ToList();

            // Lentelių id neturi AUTO_INCREMENT, todėl naujas id = didžiausias + 1
            int kitasParduotuvesId = parduotuves.Count == 0 ? 1 : parduotuves.Max(p => p.Id) + 1;
            int kitasPasiulymoId = db.PrekesPasiulymai.Any() ? db.PrekesPasiulymai.Max(p => p.Id) + 1 : 1;

            foreach (PasiulymoRezultatas surinktas in surinkti)
            {
                if (!Uri.TryCreate(surinktas.Nuoroda, UriKind.Absolute, out Uri nuoroda) ||
                    (nuoroda.Scheme != Uri.UriSchemeHttp && nuoroda.Scheme != Uri.UriSchemeHttps) ||
                    surinktas.Nuoroda.Length > 2048)
                {
                    continue;
                }

                InternetineParduotuve parduotuve = parduotuves.FirstOrDefault(p =>
                    p.Pavadinimas.Equals(surinktas.Parduotuve, StringComparison.OrdinalIgnoreCase));
                if (parduotuve == null)
                {
                    parduotuve = new InternetineParduotuve
                    {
                        Id = kitasParduotuvesId++,
                        Pavadinimas = surinktas.Parduotuve,
                        SvetainesAdresas = nuoroda.GetLeftPart(UriPartial.Authority)
                    };
                    parduotuves.Add(parduotuve);
                    db.InternetinesParduotuves.Add(parduotuve);
                }

                PrekesPasiulymas pasiulymas = esami.FirstOrDefault(p => p.ParduotuveId == parduotuve.Id);
                if (pasiulymas == null)
                {
                    pasiulymas = new PrekesPasiulymas
                    {
                        Id = kitasPasiulymoId++,
                        PrekeId = prekeId,
                        ParduotuveId = parduotuve.Id
                    };
                    esami.Add(pasiulymas);
                    db.PrekesPasiulymai.Add(pasiulymas);
                }

                pasiulymas.Kaina = surinktas.Kaina;
                pasiulymas.Nuoroda = surinktas.Nuoroda;
                pasiulymas.SurinkimoData = surinktas.SurinkimoData.Date;
                // Jei parduotuvė prieinamumo nenurodo, laikoma, kad prekę galima įsigyti (stulpelis NOT NULL)
                pasiulymas.Prieinama = surinktas.Prieinama ?? true;
            }

            db.SaveChanges();
        }
    }
}
