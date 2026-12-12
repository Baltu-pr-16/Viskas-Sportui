namespace ViskasSportui.Models;

// Intensyvumo skaičiavimo formos duomenys (ne DB esybė). Reikšmės neprivalomos, nes gali būti įkeliamos iš CSV.
public class IntensyvumoDuomenys
{
    public int? Trukme { get; set; }   // minutėmis
    public int? Pulsas { get; set; }   // dūžiai per minutę
    public int? Apkrova { get; set; }  // 1–10 (subjektyvus sunkumas)
}

public class IntensyvumoRezultatas
{
    public int Trukme { get; set; }
    public int Pulsas { get; set; }
    public int Apkrova { get; set; }
    public string Lygis { get; set; } = "";   // Žemas / Vidutinis / Aukštas (kaip Treniruote.Intensyvumas)
    public int Kruvis { get; set; }           // trukmė × apkrova
    public bool IsCsv { get; set; }
}
