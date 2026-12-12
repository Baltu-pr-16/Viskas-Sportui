#@(#) script.ddl

DROP TABLE IF EXISTS treniruote;
DROP TABLE IF EXISTS prekes_savybe;
DROP TABLE IF EXISTS prekes_pasiulymas;
DROP TABLE IF EXISTS naudotojo_perziureti_renginiai;
DROP TABLE IF EXISTS naudotojo_megstamos_sporto_sakos;
DROP TABLE IF EXISTS naudotojo_megstami_renginiai;
DROP TABLE IF EXISTS marsruto_kelio_atkarpos;
DROP TABLE IF EXISTS treniruociu_programa;
DROP TABLE IF EXISTS sporto_renginys;
DROP TABLE IF EXISTS sporto_preke;
DROP TABLE IF EXISTS naudotojas;
DROP TABLE IF EXISTS marsrutas;
DROP TABLE IF EXISTS kelio_atkarpa;
DROP TABLE IF EXISTS naudotojo_role;
DROP TABLE IF EXISTS sporto_vieta;
DROP TABLE IF EXISTS sporto_saka;
DROP TABLE IF EXISTS kelio_mazgas;
DROP TABLE IF EXISTS internetine_parduotuve;
CREATE TABLE internetine_parduotuve
(
	pavadinimas varchar (100) NOT NULL,
	svetaines_adresas varchar (2048) NOT NULL,
	aprasymas text NULL,
	id integer NOT NULL,
	PRIMARY KEY(id)
);

CREATE TABLE kelio_mazgas
(
	platuma double precision NOT NULL,
	ilguma double precision NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	PRIMARY KEY(id)
);

CREATE TABLE sporto_saka
(
	pavadinimas varchar (100) NOT NULL,
	aprasymas text NULL,
	id integer NOT NULL,
	PRIMARY KEY(id)
);

CREATE TABLE sporto_vieta
(
	pavadinimas varchar (150) NOT NULL,
	aprasymas text NULL,
	adresas varchar (255) NOT NULL,
	platuma double precision NOT NULL,
	ilguma double precision NOT NULL,
	tipas varchar (100) NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	PRIMARY KEY(id)
);

CREATE TABLE naudotojo_role
(
	id integer NOT NULL,
	name varchar (30) NOT NULL,
	PRIMARY KEY(id)
);
INSERT INTO naudotojo_role(id, name) VALUES(1, 'Registruotas');
INSERT INTO naudotojo_role(id, name) VALUES(2, 'Administratorius');

CREATE TABLE kelio_atkarpa
(
	atstumas double precision NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	fk_pradzios_mazgas integer NOT NULL,
	fk_pabaigos_mazgas integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT prasideda FOREIGN KEY(fk_pradzios_mazgas) REFERENCES kelio_mazgas (id),
	CONSTRAINT baigiasi FOREIGN KEY(fk_pabaigos_mazgas) REFERENCES kelio_mazgas (id)
);

CREATE TABLE marsrutas
(
	pradzios_platuma double precision NOT NULL,
	pradzios_ilguma double precision NOT NULL,
	bendras_atstumas double precision NOT NULL,
	sudarymo_data date NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	fk_sporto_vieta integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT veda_i FOREIGN KEY(fk_sporto_vieta) REFERENCES sporto_vieta (id)
);

CREATE TABLE naudotojas
(
	vardas varchar (100) NOT NULL,
	el_pastas varchar (255) NOT NULL,
	slaptazodis varchar (255) NOT NULL,
	registracijos_data date NOT NULL,
	vieta varchar (255) NULL,
	fk_naudotojo_role integer NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	PRIMARY KEY(id),
	CONSTRAINT turi_role FOREIGN KEY(fk_naudotojo_role) REFERENCES naudotojo_role (id)
);

CREATE TABLE sporto_preke
(
	pavadinimas varchar (150) NOT NULL,
	gamintojas varchar (100) NOT NULL,
	modelis varchar (100) NULL,
	aprasymas text NULL,
	kategorija varchar (100) NOT NULL,
	id integer NOT NULL,
	fk_sporto_saka integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT priklauso_preke FOREIGN KEY(fk_sporto_saka) REFERENCES sporto_saka (id)
);

CREATE TABLE sporto_renginys
(
	pavadinimas varchar (150) NOT NULL,
	aprasymas text NOT NULL,
	pradzios_data date NOT NULL,
	pabaigos_data date NOT NULL,
	vieta varchar (255) NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	fk_sporto_saka integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT priklauso_renginys FOREIGN KEY(fk_sporto_saka) REFERENCES sporto_saka (id)
);

CREATE TABLE treniruociu_programa
(
	pavadinimas varchar (150) NOT NULL,
	aprasymas text NULL,
	pratimai text NOT NULL,
	tikslas varchar (100) NOT NULL,
	sunkumo_lygis varchar (50) NOT NULL,
	trukme_savaitemis integer NOT NULL,
	treniruociu_skaicius_per_savaite integer NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	fk_sporto_saka integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT priklauso_programa FOREIGN KEY(fk_sporto_saka) REFERENCES sporto_saka (id)
);

CREATE TABLE marsruto_kelio_atkarpos
(
	fk_kelio_atkarpa integer NOT NULL,
	fk_marsrutas integer NOT NULL,
	PRIMARY KEY(fk_kelio_atkarpa, fk_marsrutas),
	CONSTRAINT sudarytas_is_atkarpa FOREIGN KEY(fk_kelio_atkarpa) REFERENCES kelio_atkarpa (id),
	CONSTRAINT sudarytas_is_marsrutas FOREIGN KEY(fk_marsrutas) REFERENCES marsrutas (id)
);

CREATE TABLE naudotojo_megstami_renginiai
(
	fk_sporto_renginys integer NOT NULL,
	fk_naudotojas integer NOT NULL,
	PRIMARY KEY(fk_sporto_renginys, fk_naudotojas),
	CONSTRAINT megsta_renginys FOREIGN KEY(fk_sporto_renginys) REFERENCES sporto_renginys (id),
	CONSTRAINT megsta_naudotojas FOREIGN KEY(fk_naudotojas) REFERENCES naudotojas (id)
);

CREATE TABLE naudotojo_megstamos_sporto_sakos
(
	fk_sporto_saka integer NOT NULL,
	fk_naudotojas integer NOT NULL,
	PRIMARY KEY(fk_sporto_saka, fk_naudotojas),
	CONSTRAINT domisi_saka FOREIGN KEY(fk_sporto_saka) REFERENCES sporto_saka (id),
	CONSTRAINT domisi_naudotojas FOREIGN KEY(fk_naudotojas) REFERENCES naudotojas (id)
);

CREATE TABLE naudotojo_perziureti_renginiai
(
	fk_sporto_renginys integer NOT NULL,
	fk_naudotojas integer NOT NULL,
	PRIMARY KEY(fk_sporto_renginys, fk_naudotojas),
	CONSTRAINT perziuri_renginys FOREIGN KEY(fk_sporto_renginys) REFERENCES sporto_renginys (id),
	CONSTRAINT perziuri_naudotojas FOREIGN KEY(fk_naudotojas) REFERENCES naudotojas (id)
);

CREATE TABLE prekes_pasiulymas
(
	kaina decimal (10,2) NOT NULL,
	nuoroda varchar (2048) NOT NULL,
	surinkimo_data date NOT NULL,
	prieinamumas boolean NOT NULL,
	id integer NOT NULL,
	fk_internetine_parduotuve integer NOT NULL,
	fk_sporto_preke integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT pateikia FOREIGN KEY(fk_internetine_parduotuve) REFERENCES internetine_parduotuve (id),
	CONSTRAINT turi_pasiulyma FOREIGN KEY(fk_sporto_preke) REFERENCES sporto_preke (id)
);

CREATE TABLE prekes_savybe
(
	pavadinimas varchar (100) NOT NULL,
	reiksme varchar (255) NOT NULL,
	matavimo_vienetas varchar (30) NULL,
	id integer NOT NULL,
	fk_sporto_preke integer NOT NULL,
	PRIMARY KEY(id),
	CONSTRAINT turi_savybe FOREIGN KEY(fk_sporto_preke) REFERENCES sporto_preke (id)
);

CREATE TABLE treniruote
(
	pavadinimas varchar (150) NOT NULL,
	tikslas varchar (100) NULL,
	trukme_minutemis integer NOT NULL,
	aprasymas text NULL,
	intensyvumas varchar (50) NOT NULL,
	sudarymo_data date NOT NULL,
	id integer NOT NULL AUTO_INCREMENT,
	fk_naudotojas integer NOT NULL,
	fk_treniruociu_programa integer NULL,
	PRIMARY KEY(id),
	CONSTRAINT turi_treniruote FOREIGN KEY(fk_naudotojas) REFERENCES naudotojas (id),
	CONSTRAINT priklauso_treniruote FOREIGN KEY(fk_treniruociu_programa) REFERENCES treniruociu_programa (id)
);
