using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Maršrutų sudarymo valdiklis“ (3.30, 4.1 pav.).
// Naudoja esybes „Kelio mazgas“, „Kelio atkarpa“ ir „Maršrutas“.
//
// Šis valdiklis neturi savo langų: jį sukuria ir kviečia „Sporto vietų valdiklis“.
// [NonController] reiškia, kad ASP.NET jo nelaiko puslapių valdikliu,
// todėl naršyklėje adresu jo atidaryti negalima.
//
// Metodai kviečiami tokia tvarka (kaip 3.6 pav. sekų diagramoje):
//   1. ApskaiciuotiTrumpiausiusAtstumus – vieną kartą, nuo pradžios taško;
//   2. AtstumasIkiVietos – kiekvienai sporto vietai, kad būtų galima atrinkti ir surikiuoti;
//   3. SudarytiMarsruta – kiekvienai parinktai sporto vietai.
[NonController]
public class MarsrutuSudarymoController
{
    private ViskasSportuiDb db;

    // Kelių grafas, nuskaitytas iš DB
    private List<KelioMazgas> mazgai = new List<KelioMazgas>();
    private List<KelioAtkarpa> atkarpos = new List<KelioAtkarpa>();

    // Pradžios taškas ir jam artimiausias kelio mazgas
    private double pradziosPlatuma;
    private double pradziosIlguma;
    private int pradziosMazgoId;

    // Trumpiausias žinomas atstumas (km) nuo pradžios mazgo iki mazgo: atstumai[mazgo id] = km
    private Dictionary<int, double> atstumai = new Dictionary<int, double>();

    // Kuria atkarpa trumpiausiu keliu ateinama į mazgą: atejimoAtkarpos[mazgo id] = atkarpa.
    // Iš šių atkarpų vėliau atkuriamas maršrutas.
    private Dictionary<int, KelioAtkarpa> atejimoAtkarpos = new Dictionary<int, KelioAtkarpa>();

    public MarsrutuSudarymoController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // 3.6 pav., 5 žingsnis: „Apskaičiuoti trumpiausius atstumus kelių grafe“.
    // Naudojamas Dijkstros algoritmas:
    //   - pradžios mazgo atstumas 0;
    //   - kaskart imamas artimiausias dar neaplankytas mazgas;
    //   - per jį patikslinami kaimyninių mazgų atstumai;
    //   - kartojama, kol neaplankytų pasiekiamų mazgų nelieka.
    public void ApskaiciuotiTrumpiausiusAtstumus(double platuma, double ilguma)
    {
        mazgai = db.KelioMazgai.ToList();
        atkarpos = db.KelioAtkarpos.ToList();
        pradziosPlatuma = platuma;
        pradziosIlguma = ilguma;

        KelioMazgas pradzia = ArtimiausiasMazgas(platuma, ilguma);
        if (pradzia == null)
        {
            // Kelių grafas tuščias: nė vienas mazgas nepasiekiamas
            return;
        }
        pradziosMazgoId = pradzia.Id;
        atstumai[pradzia.Id] = 0;

        List<int> aplankyti = new List<int>();
        bool yraNeaplankytu = true;
        while (yraNeaplankytu)
        {
            int dabartinis = ArtimiausiasNeaplankytasMazgas(aplankyti);
            if (dabartinis == -1)
            {
                yraNeaplankytu = false;
            }
            else
            {
                aplankyti.Add(dabartinis);
                PatikslintiKaimynuAtstumus(dabartinis);
            }
        }
    }

    // Trumpiausias atstumas kelių grafe iki sporto vietos (iki jai artimiausio mazgo).
    // Jei vieta nepasiekiama, grąžinama -1.
    public double AtstumasIkiVietos(SportoVieta vieta)
    {
        KelioMazgas mazgas = ArtimiausiasMazgas(vieta.Platuma, vieta.Ilguma);
        if (mazgas == null)
        {
            return -1;
        }
        if (!atstumai.ContainsKey(mazgas.Id))
        {
            return -1;
        }
        return atstumai[mazgas.Id];
    }

    // 3.6 pav., 8–9 žingsniai: „Nustatyti trumpiausių kelių atkarpas pagal kelio mazgus“
    // ir „Sudaryti trumpiausius maršrutus iki parinktų sporto vietų“. Maršrutas išsaugomas DB.
    public MarsrutoRezultatas SudarytiMarsruta(SportoVieta vieta)
    {
        KelioMazgas tikslas = ArtimiausiasMazgas(vieta.Platuma, vieta.Ilguma);

        // Kelias atkuriamas einant atgal: nuo tikslo mazgo iki pradžios mazgo.
        // Kiekviena rasta atkarpa įterpiama į sąrašo pradžią, todėl sąrašas
        // gaunamas teisinga tvarka – nuo pradžios iki tikslo.
        List<KelioAtkarpa> kelias = new List<KelioAtkarpa>();
        int mazgoId = tikslas.Id;
        while (mazgoId != pradziosMazgoId)
        {
            KelioAtkarpa atkarpa = atejimoAtkarpos[mazgoId];
            kelias.Insert(0, atkarpa);
            mazgoId = KitasAtkarposGalas(atkarpa, mazgoId);
        }

        Marsrutas marsrutas = new Marsrutas();
        marsrutas.PradziosPlatuma = pradziosPlatuma;
        marsrutas.PradziosIlguma = pradziosIlguma;
        marsrutas.BendrasAtstumas = atstumai[tikslas.Id];
        marsrutas.SudarymoData = DateTime.Today;
        marsrutas.FkSportoVieta = vieta.Id;

        // Pagal esybių modelį maršrutas sudarytas iš bent vienos kelio atkarpos (1..*).
        // Jei pradžios taškas prie pat sporto vietos, kelio nereikia ir maršrutas neišsaugomas.
        if (kelias.Count > 0)
        {
            db.Marsrutai.Add(marsrutas);
            db.SaveChanges();

            // Ryšys „sudarytas iš“ saugomas tarpinėje lentelėje „marsruto_kelio_atkarpos“.
            // Jai atskiros klasės nėra, todėl eilutės įrašomos SQL sakiniu.
            // {atkarpa.Id} ir {marsrutas.Id} EF perduoda kaip parametrus, o ne įklijuoja į tekstą,
            // todėl SQL injekcijos pavojaus nėra.
            foreach (KelioAtkarpa atkarpa in kelias)
            {
                db.Database.ExecuteSql($"INSERT INTO marsruto_kelio_atkarpos(fk_kelio_atkarpa, fk_marsrutas) VALUES ({atkarpa.Id}, {marsrutas.Id})");
            }
        }

        MarsrutoRezultatas rezultatas = new MarsrutoRezultatas();
        rezultatas.Vieta = vieta;
        rezultatas.Marsrutas = marsrutas;
        rezultatas.KelioAtkarpos = kelias;
        return rezultatas;
    }

    // ---------- Pagalbiniai metodai ----------

    // Dijkstros algoritmo žingsnis: randamas dar neaplankytas mazgas su mažiausiu atstumu.
    // Jei tokių nebeliko, grąžinama -1.
    private int ArtimiausiasNeaplankytasMazgas(List<int> aplankyti)
    {
        int artimiausias = -1;
        double maziausiasAtstumas = double.MaxValue;
        foreach (int mazgoId in atstumai.Keys)
        {
            if (!aplankyti.Contains(mazgoId) && atstumai[mazgoId] < maziausiasAtstumas)
            {
                artimiausias = mazgoId;
                maziausiasAtstumas = atstumai[mazgoId];
            }
        }
        return artimiausias;
    }

    // Dijkstros algoritmo žingsnis: per nurodytą mazgą patikslinami kaimyninių mazgų atstumai.
    // Jei per šį mazgą iki kaimyno gaunasi trumpiau nei buvo žinoma, atstumas pakeičiamas.
    private void PatikslintiKaimynuAtstumus(int mazgoId)
    {
        foreach (KelioAtkarpa atkarpa in atkarpos)
        {
            // Atkarpa laikoma dvikrype: ja galima eiti abiem kryptimis
            bool atkarpaPrieMazgo = atkarpa.FkPradziosMazgas == mazgoId || atkarpa.FkPabaigosMazgas == mazgoId;
            if (atkarpaPrieMazgo)
            {
                int kaimynas = KitasAtkarposGalas(atkarpa, mazgoId);
                double naujasAtstumas = atstumai[mazgoId] + atkarpa.Atstumas;

                if (!atstumai.ContainsKey(kaimynas))
                {
                    // Kaimynas pasiektas pirmą kartą
                    atstumai[kaimynas] = naujasAtstumas;
                    atejimoAtkarpos[kaimynas] = atkarpa;
                }
                else if (naujasAtstumas < atstumai[kaimynas])
                {
                    // Rastas trumpesnis kelias iki kaimyno
                    atstumai[kaimynas] = naujasAtstumas;
                    atejimoAtkarpos[kaimynas] = atkarpa;
                }
            }
        }
    }

    // Grąžina kitą atkarpos galą: jei stovime atkarpos pradžioje – jos pabaigą, ir atvirkščiai
    private int KitasAtkarposGalas(KelioAtkarpa atkarpa, int mazgoId)
    {
        if (atkarpa.FkPradziosMazgas == mazgoId)
        {
            return atkarpa.FkPabaigosMazgas;
        }
        else
        {
            return atkarpa.FkPradziosMazgas;
        }
    }

    // Kelio mazgas, esantis arčiausiai nurodytų koordinačių. Jei mazgų nėra, grąžinama null.
    // Atstumas lyginamas pagal koordinačių skirtumų kvadratų sumą (Pitagoro teorema be šaknies):
    // šaknis nereikalinga, nes ieškome tik mažiausio, o mažame plote to pakanka.
    private KelioMazgas ArtimiausiasMazgas(double platuma, double ilguma)
    {
        KelioMazgas artimiausias = null;
        double maziausias = double.MaxValue;
        foreach (KelioMazgas mazgas in mazgai)
        {
            double skirtumasPlatumos = mazgas.Platuma - platuma;
            double skirtumasIlgumos = mazgas.Ilguma - ilguma;
            double atstumas = skirtumasPlatumos * skirtumasPlatumos + skirtumasIlgumos * skirtumasIlgumos;
            if (atstumas < maziausias)
            {
                maziausias = atstumas;
                artimiausias = mazgas;
            }
        }
        return artimiausias;
    }
}

// Techninė klasė vienam rezultatų lango įrašui: sporto vieta, maršrutas iki jos ir maršruto atkarpos
public class MarsrutoRezultatas
{
    public SportoVieta Vieta { get; set; }
    public Marsrutas Marsrutas { get; set; }
    public List<KelioAtkarpa> KelioAtkarpos { get; set; }
}
