-- RankingUTyP - Consultas de solo lectura para verificar los datos de práctica.
-- Antes de cargar: se esperan cuatro conteos en cero.
-- Después de cargar: se esperan 5 ediciones, 3 disciplinas, 3 universidades y 6 resultados.
SELECT 'Ediciones' AS Tabla, COUNT(*) AS Total FROM `ranking_utyp_db`.`Ediciones`
UNION ALL
SELECT 'Disciplinas', COUNT(*) FROM `ranking_utyp_db`.`Disciplinas`
UNION ALL
SELECT 'Universidades', COUNT(*) FROM `ranking_utyp_db`.`Universidades`
UNION ALL
SELECT 'ResultadosEncuentro', COUNT(*) FROM `ranking_utyp_db`.`ResultadosEncuentro`;

-- JOIN resuelve los nombres que el registro de resultado guarda como identificadores.
-- Para reproducir la pantalla 2026 > Baile de Salón, usar el filtro comentado.
SELECT e.Anio, d.Nombre AS Disciplina, u.Nombre AS Universidad, r.Posicion
FROM `ranking_utyp_db`.`ResultadosEncuentro` AS r
JOIN `ranking_utyp_db`.`Ediciones` AS e ON e.Id = r.EdicionId
JOIN `ranking_utyp_db`.`Disciplinas` AS d ON d.Id = r.DisciplinaId
JOIN `ranking_utyp_db`.`Universidades` AS u ON u.Id = r.UniversidadId
-- WHERE e.Id = 1 AND d.Id = 1
ORDER BY e.Anio DESC, d.Nombre, r.Id;

-- LEFT JOIN conserva las ediciones sin coincidencias.
-- COUNT(r.Id) cuenta resultados reales: para 2023 debe devolver cero.
SELECT e.Anio, COUNT(r.Id) AS TotalResultados
FROM `ranking_utyp_db`.`Ediciones` AS e
LEFT JOIN `ranking_utyp_db`.`ResultadosEncuentro` AS r ON r.EdicionId = e.Id
GROUP BY e.Id, e.Anio
ORDER BY e.Anio DESC, e.Id;
