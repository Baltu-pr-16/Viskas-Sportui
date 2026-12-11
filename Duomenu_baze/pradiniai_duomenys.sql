-- Pradiniai duomenys „Viskas Sportui“ duomenų bazei.
-- Importuojami po script.ddl.

-- Naudotojai. Slaptažodžiai saugomi kaip maiša (PasswordHasher):
-- admin@viskassportui.lt / admin123, naudotojas@viskassportui.lt / naudotojas123
INSERT INTO naudotojas(vardas, el_pastas, slaptazodis, registracijos_data, vieta, fk_naudotojo_role, id) VALUES
('Administratorius', 'admin@viskassportui.lt', 'AQAAAAIAAYagAAAAEObAKcZbG5K7iQdPIgctydl8xrqeWRHpy5nu8/uOi2UOSnRffxCrtXs7p9IyUS0IhQ==', '2026-11-01', NULL, 2, 1),
('Naudotojas', 'naudotojas@viskassportui.lt', 'AQAAAAIAAYagAAAAEN/Ul2PZJoeY9lgRryi24h42UKijGOgg/NgSGomJUQUwmplajCY+kaZyXW1bsyEAZg==', '2026-11-01', 'Kaunas', 1, 2);

-- Sporto vietos
INSERT INTO sporto_vieta(pavadinimas, aprasymas, adresas, platuma, ilguma, tipas, id) VALUES
('Žalgirio arena', 'Daugiafunkcė arena krepšinio rungtynėms ir sporto renginiams.', 'Karaliaus Mindaugo pr. 50, Kaunas', 54.8905, 23.9146, 'Arena', 1),
('S. Dariaus ir S. Girėno stadionas', 'Futbolo ir lengvosios atletikos stadionas.', 'Perkūno al. 5, Kaunas', 54.8977, 23.9343, 'Stadionas', 2),
('Santakos parkas', 'Pasivaikščiojimo ir bėgimo takai prie Nemuno ir Neries santakos.', 'Santakos parkas, Kaunas', 54.8975, 23.8835, 'Parkas', 3),
('Ąžuolyno parkas', 'Didžiausias Europoje miesto ąžuolynas su bėgimo takais.', 'Ąžuolyno parkas, Kaunas', 54.901, 23.9395, 'Parkas', 4);

-- Kelių grafo mazgai (apytikslės Kauno centro sankryžų koordinatės)
INSERT INTO kelio_mazgas(platuma, ilguma, id) VALUES
(54.8972, 23.885, 1), -- Santakos parkas
(54.8968, 23.89, 2), -- Rotušės aikštė
(54.896, 23.896, 3), -- Vilniaus g.
(54.897, 23.899, 4), -- Laisvės al. pradžia
(54.8975, 23.908, 5), -- Laisvės al. / Maironio g.
(54.8978, 23.915, 6), -- Laisvės al. / S. Daukanto g.
(54.8985, 23.923, 7), -- Nepriklausomybės a.
(54.893, 23.897, 8), -- K. Mindaugo pr. / Vilniaus g.
(54.8925, 23.908, 9), -- K. Mindaugo pr. / Maironio g.
(54.892, 23.915, 10), -- K. Mindaugo pr. / Žalgirio arenos tiltas
(54.8905, 23.9146, 11), -- Žalgirio arena
(54.893, 23.925, 12), -- K. Mindaugo pr. / Vytauto pr.
(54.896, 23.926, 13), -- Vytauto pr.
(54.898, 23.93, 14), -- Vytauto parkas
(54.8977, 23.9343, 15), -- Stadionas (Perkūno al.)
(54.9005, 23.94, 16); -- Ąžuolynas (Perkūno al.)

-- Kelių grafo atkarpos. Atstumas kilometrais apskaičiuotas iš mazgų koordinačių.
INSERT INTO kelio_atkarpa(atstumas, id, fk_pradzios_mazgas, fk_pabaigos_mazgas) VALUES
(0.323, 1, 1, 2),
(0.394, 2, 2, 3),
(0.222, 3, 3, 4),
(0.578, 4, 4, 5),
(0.449, 5, 5, 6),
(0.517, 6, 6, 7),
(0.898, 7, 1, 8),
(0.34, 8, 3, 8),
(0.706, 9, 8, 9),
(0.451, 10, 9, 10),
(0.169, 11, 10, 11),
(0.649, 12, 10, 12),
(0.34, 13, 12, 13),
(0.556, 14, 5, 9),
(0.645, 15, 6, 10),
(0.338, 16, 13, 7),
(0.339, 17, 13, 14),
(0.451, 18, 7, 14),
(0.277, 19, 14, 15),
(0.479, 20, 15, 16);
