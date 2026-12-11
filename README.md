# Viskas Sportui

„Viskas Sportui“ – internetinė informacinė sistema, skirta su sportu susijusios informacijos paieškai ir palyginimui vienoje vietoje.

## Paleidimas

Reikalingi [.NET 10 SDK](https://dotnet.microsoft.com/download), [Git](https://git-scm.com/downloads) ir MySQL serveris (pvz. [XAMPP](https://www.apachefriends.org/)).

Projekto atsisiuntimas:

```
git clone https://github.com/Baltu-pr-16/Viskas-Sportui.git
cd Viskas-Sportui
```

### Duomenų bazė

Paleidus MySQL (XAMPP valdymo skydelyje – „MySQL“ → „Start“), sukuriama duomenų bazė ir importuojami du skriptai iš aplanko `Duomenu_baze`:

```
mysql -u root -e "CREATE DATABASE viskas_sportui CHARACTER SET utf8mb4 COLLATE utf8mb4_lithuanian_ci"
mysql -u root viskas_sportui < Duomenu_baze/script.ddl
mysql -u root viskas_sportui < Duomenu_baze/pradiniai_duomenys.sql
```

Tą patį galima atlikti per phpMyAdmin: sukurti duomenų bazę `viskas_sportui` ir importuoti abu failus (pirmiausia `script.ddl`).

- `script.ddl` – lentelės pagal galutinę duomenų bazės schemą;
- `pradiniai_duomenys.sql` – kelių grafas, sporto vietos ir pradinės paskyros.

Kelių grafas (Kauno centro gatvės ir pėsčiųjų takai) ir sporto vietų koordinatės paruoštos iš [OpenStreetMap](https://www.openstreetmap.org/copyright) duomenų (© OpenStreetMap contributors, ODbL licencija). Duomenys į DB įrašomi vieną kartą, o maršrutus sistema skaičiuoja tik pagal savo duomenų bazę.

Prisijungimo prie duomenų bazės nustatymai saugomi faile `ViskasSportui/appsettings.json` (numatyta: `localhost:3306`, naudotojas `root` be slaptažodžio).

### Programa

```
dotnet run --project ViskasSportui
```

Paleista programa pasiekiama naršyklėje adresu <http://localhost:5080>, o sustabdoma terminale paspaudus `Ctrl+C`.

Projektą taip pat galima atidaryti per Visual Studio arba Rider (`ViskasSportui.sln`) ir paleisti mygtuku „Run“.

## Pradinės paskyros

| El. paštas | Slaptažodis | Rolė |
|---|---|---|
| admin@viskassportui.lt | admin123 | Administratorius |
| naudotojas@viskassportui.lt | naudotojas123 | Registruotas naudotojas |

## Struktūra

Struktūra atitinka sistemos architektūrą (MVC):

```
Duomenu_baze/       duomenų bazės skriptai
ViskasSportui/
  Controllers/      valdikliai
  Models/           esybių klasės
  Views/            langai, suskirstyti pagal posistemes
  wwwroot/css/      stilius
```

---

© 2026 komanda „Baltų pr. 16“ · Informacinių sistemų pagrindai (P170B114)
