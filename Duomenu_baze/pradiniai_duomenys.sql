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
('Ąžuolyno parkas', 'Didžiausias Europoje miesto ąžuolynas su bėgimo takais.', 'Ąžuolyno parkas, Kaunas', 54.901, 23.9395, 'Parkas', 4),
('Vytauto parkas', 'Parkas su pasivaikščiojimo takais šalia S. Dariaus ir S. Girėno stadiono.', 'Vytauto parkas, Kaunas', 54.896, 23.9295, 'Parkas', 5),
('Nemuno sala', 'Sala su pasivaikščiojimo ir bėgimo takais šalia Žalgirio arenos.', 'Nemuno sala, Kaunas', 54.8888, 23.918, 'Parkas', 6);

-- Kelių grafo mazgai (apytikslės Kauno centro, Žaliakalnio, Nemuno salos ir Aleksoto sankryžų koordinatės)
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
(54.9005, 23.94, 16), -- Ąžuolynas (Perkūno al.)
(54.8995, 23.899, 17), -- K. Donelaičio g. / Vilniaus g.
(54.9003, 23.908, 18), -- K. Donelaičio g. / Maironio g.
(54.9006, 23.915, 19), -- K. Donelaičio g. / S. Daukanto g.
(54.9012, 23.923, 20), -- K. Donelaičio g. / Vytauto pr.
(54.902, 23.931, 21), -- Savanorių pr. pradžia
(54.903, 23.936, 22), -- Perkūno al. / Savanorių pr.
(54.9035, 23.908, 23), -- Žaliakalnio funikulierius
(54.9045, 23.918, 24), -- J. Basanavičiaus g.
(54.9055, 23.928, 25), -- Kristaus Prisikėlimo bažnyčia
(54.906, 23.939, 26), -- Ąžuolyno g.
(54.9045, 23.946, 27), -- Dainų slėnis
(54.901, 23.948, 28), -- Ąžuolyno parkas (rytinė dalis)
(54.8895, 23.908, 29), -- Nemuno sala (vakarinė dalis)
(54.8885, 23.922, 30), -- Nemuno sala (rytinė dalis)
(54.8905, 23.93, 31), -- Nemuno sala / Vytauto pr.
(54.889, 23.897, 32), -- Aleksoto tiltas (Aleksoto pusė)
(54.8862, 23.893, 33), -- Aleksoto funikulierius
(54.8858, 23.903, 34), -- Veiverių g.
(54.899, 23.887, 35); -- Kauno pilis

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
(0.479, 20, 15, 16),
(0.278, 21, 4, 17),
(0.582, 22, 17, 18),
(0.311, 23, 5, 18),
(0.449, 24, 18, 19),
(0.311, 25, 6, 19),
(0.516, 26, 19, 20),
(0.3, 27, 7, 20),
(0.519, 28, 20, 21),
(0.449, 29, 14, 21),
(0.338, 30, 21, 22),
(0.378, 31, 22, 16),
(0.356, 32, 18, 23),
(0.649, 33, 23, 24),
(0.474, 34, 19, 24),
(0.649, 35, 24, 25),
(0.434, 36, 21, 25),
(0.705, 37, 25, 26),
(0.385, 38, 22, 26),
(0.478, 39, 26, 27),
(0.41, 40, 27, 28),
(0.515, 41, 16, 28),
(0.436, 42, 11, 29),
(0.523, 43, 11, 30),
(0.558, 44, 30, 31),
(0.424, 45, 31, 12),
(0.445, 46, 8, 32),
(0.403, 47, 32, 33),
(0.523, 48, 32, 34),
(0.238, 49, 1, 35),
(0.311, 50, 35, 2),
(0.769, 51, 35, 17);
