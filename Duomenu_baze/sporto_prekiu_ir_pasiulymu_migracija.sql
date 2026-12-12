-- Paleisti po script.ddl ir pradiniai_duomenys.sql.
-- Sporto prekių ir kainų palyginimo posistemės pradiniai duomenys. Lentelių struktūra nekeičiama (DB schema).
SET NAMES utf8mb4;

-- Sporto šakos (sporto_saka) įterpiamos pradiniai_duomenys.sql: 1 Krepšinis, 2 Futbolas, 3 Bėgimas, 6 Fitnesas ir Gym
INSERT INTO sporto_preke
	(id, pavadinimas, gamintojas, modelis, aprasymas, kategorija, fk_sporto_saka)
VALUES
	(1, 'Krepšinio kamuolys', 'Spalding', 'TF-1000', 'Aukščiausios kokybės kompozitinės odos kamuolys, skirtas varžyboms patalpose.', 'Kamuoliai', 1),
	(2, 'Bėgimo bateliai', 'Nike', 'Pegasus 42', 'Universalūs bėgimo bateliai su ReactX puta ir Air Zoom amortizacija kasdienėms treniruotėms.', 'Avalynė', 3),
	(3, 'Futbolo kamuolys', 'Adidas', 'Tiro Pro', 'FIFA Quality Pro sertifikuotas besiūlis varžybų ir treniruočių kamuolys.', 'Kamuoliai', 2),
	(4, 'Širdies ritmo diržas', 'Polar', 'H10', 'Tikslus krūtinės širdies ritmo jutiklis su Bluetooth ir ANT+ ryšiu sportui.', 'Pulsometrai', 6)
ON DUPLICATE KEY UPDATE
	pavadinimas = VALUES(pavadinimas),
	gamintojas = VALUES(gamintojas),
	modelis = VALUES(modelis),
	aprasymas = VALUES(aprasymas),
	kategorija = VALUES(kategorija),
	fk_sporto_saka = VALUES(fk_sporto_saka);

INSERT INTO prekes_savybe (id, fk_sporto_preke, pavadinimas, reiksme, matavimo_vienetas) VALUES
	(1, 1, 'Svoris', '620', 'g'),
	(2, 1, 'Dydis', '7', 'dydis'),
	(3, 1, 'Slėgis', '0.6', 'bar'),
	(4, 2, 'Svoris', '297', 'g'),
	(5, 2, 'Pado nuolydis (drop)', '10', 'mm'),
	(6, 2, 'Dydis (EU)', '43', 'dydis'),
	(7, 3, 'Svoris', '430', 'g'),
	(8, 3, 'Dydis', '5', 'dydis'),
	(9, 4, 'Svoris', '60', 'g'),
	(10, 4, 'Atsparumas vandeniui', '30', 'm'),
	(11, 4, 'Baterijos veikimas', '400', 'val.')
ON DUPLICATE KEY UPDATE
	fk_sporto_preke = VALUES(fk_sporto_preke),
	pavadinimas = VALUES(pavadinimas),
	reiksme = VALUES(reiksme),
	matavimo_vienetas = VALUES(matavimo_vienetas);
