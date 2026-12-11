# Viskas Sportui

„Viskas Sportui“ – internetinė informacinė sistema, skirta su sportu susijusios informacijos paieškai ir palyginimui vienoje vietoje.

## Paleidimas

Reikalingi [.NET 10 SDK](https://dotnet.microsoft.com/download), [Git](https://git-scm.com/downloads) ir MySQL (pvz. [XAMPP](https://www.apachefriends.org/)).

Projekto atsisiuntimas:

```
git clone https://github.com/Baltu-pr-16/Viskas-Sportui.git
cd Viskas-Sportui
```

Duomenų bazė sukuriama paleidus MySQL ir importavus du failus iš aplanko `Duomenu_baze` (pirmiausia `script.ddl`, tada `pradiniai_duomenys.sql`):

```
mysql -u root -e "CREATE DATABASE viskas_sportui CHARACTER SET utf8mb4 COLLATE utf8mb4_lithuanian_ci"
mysql -u root viskas_sportui < Duomenu_baze/script.ddl
mysql -u root viskas_sportui < Duomenu_baze/pradiniai_duomenys.sql
```

Programos paleidimas:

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

```
Duomenu_baze/     duomenų bazės skriptai
ViskasSportui/
  Controllers/    valdikliai
  Models/         esybių klasės
  Views/          langai, suskirstyti pagal posistemes
  wwwroot/css/    stilius
```

Kelių grafo ir sporto vietų koordinatės – © [OpenStreetMap](https://www.openstreetmap.org/copyright) contributors.

---

© 2026 komanda „Baltų pr. 16“ · Informacinių sistemų pagrindai (P170B114)
