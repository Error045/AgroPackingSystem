-- Dashboard: no contar como stock los bins que están en Basurero (10) o Salida (13).
-- Antes las vistas solo filtraban por estado (6,7) y los bins dejados en "Salida"
-- con estado 6 se sumaban en la pestaña Calibres y aparecían como una "cámara" más.

CREATE OR REPLACE ALGORITHM=UNDEFINED SQL SECURITY DEFINER VIEW `vw_dashboard_general` AS
SELECT
    SUM(c.kilos_netos) AS Kilos_Globales,
    COUNT(c.id) AS Bins_Globales,
    SUM(CASE WHEN c.tipos_ubicaciones_id = 1 THEN c.kilos_netos ELSE 0 END) AS Kilos_Recepcion,
    SUM(CASE WHEN c.tipos_ubicaciones_id = 1 THEN 1 ELSE 0 END) AS Bins_Recepcion,
    SUM(CASE WHEN c.tipos_ubicaciones_id <> 1 THEN c.kilos_netos ELSE 0 END) AS Kilos_Camaras,
    SUM(CASE WHEN c.tipos_ubicaciones_id <> 1 THEN 1 ELSE 0 END) AS Bins_Camaras
FROM contenedores c
WHERE c.estados_contenedores_id IN (1,6,7)
  AND c.tipos_ubicaciones_id NOT IN (10,13);

CREATE OR REPLACE ALGORITHM=UNDEFINED SQL SECURITY DEFINER VIEW `vw_tarjetas_calibres` AS
SELECT
    c.calibres_id AS id_calibre,
    cal.nombre AS Nombre_Calibre,
    COUNT(c.id) AS Bins_Totales,
    SUM(c.kilos_netos) AS Kilos_Totales,
    ROUND(SUM(c.kilos_netos) / IFNULL((
        SELECT SUM(k.kilos_netos) FROM contenedores k
        WHERE k.estados_contenedores_id IN (6,7)
          AND k.tipos_ubicaciones_id NOT IN (10,13)), 1) * 100, 1) AS Porcentaje_Totales
FROM contenedores c
JOIN calibres cal ON c.calibres_id = cal.id
WHERE c.estados_contenedores_id IN (6,7)
  AND c.tipos_ubicaciones_id NOT IN (10,13)
GROUP BY c.calibres_id, cal.nombre
ORDER BY c.calibres_id;

CREATE OR REPLACE ALGORITHM=UNDEFINED SQL SECURITY DEFINER VIEW `vw_tarjetas_inventario` AS
SELECT
    sub.id_ubicacion AS id_ubicacion,
    sub.Nombre_Ubicacion AS Nombre_Ubicacion,
    SUM(sub.Kilos_Calibre) AS Kilos_Totales,
    SUM(sub.Bins_Calibre) AS Cantidad_Bins,
    GROUP_CONCAT(CONCAT(RPAD(CONCAT('• ', sub.Nombre_Calibre), 15, ' '),
                        LPAD(FORMAT(sub.Kilos_Calibre, 0), 8, ' '), ' kg')
                 ORDER BY sub.calibres_id ASC SEPARATOR '\n') AS Detalle_Calibres
FROM (
    SELECT c.tipos_ubicaciones_id AS id_ubicacion, tu.nombre AS Nombre_Ubicacion,
           c.calibres_id AS calibres_id, cal.nombre AS Nombre_Calibre,
           SUM(c.kilos_netos) AS Kilos_Calibre, COUNT(c.id) AS Bins_Calibre
    FROM contenedores c
    JOIN tipos_ubicaciones tu ON c.tipos_ubicaciones_id = tu.id
    JOIN calibres cal ON c.calibres_id = cal.id
    WHERE c.estados_contenedores_id IN (6,7)
      AND c.tipos_ubicaciones_id NOT IN (10,13)
    GROUP BY c.tipos_ubicaciones_id, tu.nombre, c.calibres_id, cal.nombre
) sub
GROUP BY sub.id_ubicacion, sub.Nombre_Ubicacion;
