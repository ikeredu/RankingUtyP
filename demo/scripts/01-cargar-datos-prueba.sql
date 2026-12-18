-- RankingUTyP - Carga inicial de datos ficticios.
-- Usar únicamente la base de práctica ranking_utyp_db con las cuatro tablas vacías.
-- Antes de cargar, ejecutar la primera consulta de 02-verificar-datos-prueba.sql:
-- los cuatro conteos deben ser cero. Si no lo son, no ejecutar este archivo.
-- En DBeaver, usar una conexión de práctica sin cambios pendientes y modo Manual commit.
-- Verificar la carga en la misma conexión antes de confirmar. Ante cualquier error, usar Rollback.

-- Primero se cargan los catálogos. Los ID coinciden con los de la demo en memoria.
INSERT INTO `ranking_utyp_db`.`Ediciones` (`Id`, `Nombre`, `Anio`)
VALUES
    (1, 'Edición', 2026),
    (2, 'Edición', 2025),
    (3, 'Edición', 2024),
    (4, 'Edición', 2023),
    (5, 'Edición', 2015);

INSERT INTO `ranking_utyp_db`.`Disciplinas` (`Id`, `Nombre`)
VALUES
    (1, 'Baile de Salón'),
    (2, 'Fútbol'),
    (3, 'Atletismo');

INSERT INTO `ranking_utyp_db`.`Universidades` (`Id`, `Nombre`)
VALUES
    (1, 'UPC'),
    (2, 'UT'),
    (3, 'UJAT');

-- Después se cargan los resultados que referencian los catálogos.
-- La edición 4 (2023) queda sin resultados para probar el estado vacío.
INSERT INTO `ranking_utyp_db`.`ResultadosEncuentro`
    (`Id`, `EdicionId`, `DisciplinaId`, `UniversidadId`, `Posicion`)
VALUES
    (1, 1, 1, 1, 2),
    (2, 1, 1, 2, 1),
    (3, 1, 2, 1, 3),
    (4, 2, 1, 1, 1),
    (5, 3, 3, 2, 2),
    (6, 5, 2, 3, 4);

-- No hay COMMIT automático en este archivo.
-- Ejecutar las consultas de verificación en la misma conexión y usar Commit solo si coinciden.
