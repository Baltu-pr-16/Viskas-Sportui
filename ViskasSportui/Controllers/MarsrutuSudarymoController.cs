using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Maršrutų sudarymo valdiklis“ (3.30, 4.1 pav.).
// Langų neturi: jį kviečia „Sporto vietų valdiklis“, todėl naršyklė jo tiesiogiai nepasiekia ([NonController]).
// Naudoja esybes „Kelio mazgas“, „Kelio atkarpa“ ir „Maršrutas“.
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

    // Trumpiausias atstumas (km) nuo pradžios mazgo iki kiekvieno pasiekiamo mazgo
    private Dictionary<int, double> atstumai = new Dictionary<int, double>();

    // Kuria atkarpa trumpiausiu keliu ateinama į mazgą (iš jų atkuriamas maršrutas)
    private Dictionary<int, KelioAtkarpa> atejimoAtkarpos = new Dictionary<int, KelioAtkarpa>();

    public MarsrutuSudarymoController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // 3.6 pav., 5 žingsnis: „Apskaičiuoti trumpiausius atstumus kelių grafe“.
    // Dijkstros algoritmas: kaskart imamas artimiausias dar neaplankytas mazgas
    // ir per jį patikslinami kaimyninių mazgų atstumai.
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
        while (true)
        {
            // Randamas artimiausias dar neaplankytas mazgas
            int dabartinis = -1;
            double maziausias = double.MaxValue;
            foreach (KeyValuePair<int, double> pora in atstumai)
            {
                if (!aplankyti.Contains(pora.Key) && pora.Value < maziausias)
                {
                    dabartinis = pora.Key;
                    maziausias = pora.Value;
                }
            }

            // Neaplankytų pasiekiamų mazgų neliko
            if (dabartinis == -1)
            {
                break;
            }
            aplankyti.Add(dabartinis);

            // Patikslinami kaimyninių mazgų atstumai.
            // Atkarpa laikoma dvikrypte: ja galima eiti abiem kryptimis.
            foreach (KelioAtkarpa atkarpa in atkarpos)
            {
                int kaimynas = -1;
                if (atkarpa.FkPradziosMazgas == dabartinis)
                {
                    kaimynas = atkarpa.FkPabaigosMazgas;
                }
                else if (atkarpa.FkPabaigosMazgas == dabartinis)
                {
                    kaimynas = atkarpa.FkPradziosMazgas;
                }

                if (kaimynas != -1)
                {
                    double naujasAtstumas = maziausias + atkarpa.Atstumas;
                    if (!atstumai.ContainsKey(kaimynas) || naujasAtstumas < atstumai[kaimynas])
                    {
                        atstumai[kaimynas] = naujasAtstumas;
                        atejimoAtkarpos[kaimynas] = atkarpa;
                    }
                }
            }
        }
    }

    // Trumpiausias atstumas kelių grafe iki sporto vietos (iki jai artimiausio mazgo).
    // Jei vieta nepasiekiama, grąžinama -1.
    public double AtstumasIkiVietos(SportoVieta vieta)
    {
        KelioMazgas mazgas = ArtimiausiasMazgas(vieta.Platuma, vieta.Ilguma);
        if (mazgas == null || !atstumai.ContainsKey(mazgas.Id))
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

        // Einama nuo tikslo atgal iki pradžios mazgo pagal atėjimo atkarpas
        List<KelioAtkarpa> kelias = new List<KelioAtkarpa>();
        int mazgoId = tikslas.Id;
        while (mazgoId != pradziosMazgoId)
        {
            KelioAtkarpa atkarpa = atejimoAtkarpos[mazgoId];
            kelias.Insert(0, atkarpa);

            if (atkarpa.FkPradziosMazgas == mazgoId)
            {
                mazgoId = atkarpa.FkPabaigosMazgas;
            }
            else
            {
                mazgoId = atkarpa.FkPradziosMazgas;
            }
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

            // Ryšys „sudarytas iš“ saugomas tarpinėje lentelėje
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

    // Kelio mazgas, esantis arčiausiai nurodytų koordinačių. Jei mazgų nėra, grąžinama null.
    // Mažame plote užtenka palyginti koordinačių skirtumų kvadratų sumą.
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
