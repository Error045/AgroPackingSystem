-- =====================================================================
-- FUSIÓN DE ESTRUCTURA + CUADRATURA DE STOCK  (18-12-2026)
-- Base: prueba3 (volcado prueba3_17-12-2026_PM.sql, último disponible)
--
-- PARTE 1  Estructura que le falta a prueba3 (módulo bins / reprocesos),
--          igual a prueba3_14-12-2026_actualizada.sql:
--            contenedores_composicion, movimientos_fruta, reprocesos,
--            reprocesos_bines_origen, contenedores_historial.kilos_movimiento,
--            tipos_recepciones.grupo_mezcla / mezcla_solo_mismo_dueno
-- PARTE 1b Módulo guías (02_script_guias.sql): contenedores.procesos_id,
--          tipos_salidas, guias_despacho*, estado 18 "Vacío", movimiento 16;
--          y estado 20 "En Reproceso" (el código ya no usa 18 para reproceso)
-- PARTE 2  Vistas del dashboard sin Basurero (10) ni Salida (13)
--          (= docs/sql/2026-12-17_vistas_dashboard_excluir_salida.sql)
-- PARTE 3  Cuadratura: el stock vivo queda solo con bins y pallets de
--          diciembre 2026. Lo anterior se da por procesado/sacado.
-- PARTE 4  Carga de contenedores_composicion
-- PARTE 5  Triggers de composición (03_trigger_composicion.sql)
--
-- Se puede ejecutar de nuevo sin duplicar nada.
-- RESPALDO ANTES:  mysqldump -u root -p prueba3 > respaldo_antes_18-12.sql
-- =====================================================================

SET @corte      := '2026-12-01';            -- stock vivo = registrado desde esta fecha
SET @fecha_baja := '2026-11-30 23:59:59';   -- marca de los movimientos de baja de esta limpieza
SET @usuario    := 1;

-- ---------------------------------------------------------------------
-- PARTE 1. Estructura
-- ---------------------------------------------------------------------
ALTER TABLE contenedores_historial
  ADD COLUMN IF NOT EXISTS kilos_movimiento DECIMAL(10,2) NULL AFTER kilos_netos;

ALTER TABLE tipos_recepciones
  ADD COLUMN IF NOT EXISTS grupo_mezcla TINYINT(4) NOT NULL DEFAULT 1,
  ADD COLUMN IF NOT EXISTS mezcla_solo_mismo_dueno TINYINT(1) NOT NULL DEFAULT 0;

CREATE TABLE IF NOT EXISTS contenedores_composicion (
  id INT(11) NOT NULL AUTO_INCREMENT,
  contenedores_id INT(11) NOT NULL,
  recepciones_id INT(11) NOT NULL,
  kilos_netos DECIMAL(10,2) NOT NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_cont_rec (contenedores_id, recepciones_id),
  KEY idx_comp_recepcion (recepciones_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS movimientos_fruta (
  id INT(11) NOT NULL AUTO_INCREMENT,
  tipo ENUM('TRASVASE','INGRESO_RECEPCION') NOT NULL,
  contenedor_origen_id INT(11) DEFAULT NULL,
  recepciones_id_origen INT(11) DEFAULT NULL,
  contenedor_destino_id INT(11) NOT NULL,
  kilos_netos DECIMAL(10,2) NOT NULL,
  advertencias VARCHAR(500) DEFAULT NULL,
  users_id INT(11) NOT NULL,
  fecha_movimiento DATETIME NOT NULL DEFAULT current_timestamp(),
  PRIMARY KEY (id),
  KEY idx_mf_origen (contenedor_origen_id),
  KEY idx_mf_destino (contenedor_destino_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS reprocesos (
  id INT(11) NOT NULL AUTO_INCREMENT,
  procesos_id INT(11) NOT NULL,
  fecha DATE DEFAULT current_timestamp(),
  hora TIME DEFAULT current_timestamp(),
  estados_reprocesos_id INT(11) NOT NULL,
  estado TINYINT(4) NOT NULL,
  created_at TIMESTAMP NOT NULL DEFAULT current_timestamp(),
  updated_at TIMESTAMP NULL DEFAULT NULL,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

CREATE TABLE IF NOT EXISTS reprocesos_bines_origen (
  id INT(11) NOT NULL AUTO_INCREMENT,
  reprocesos_id INT(11) NOT NULL,
  recepciones_id INT(11) NOT NULL,
  contenedores_id INT(11) NOT NULL,
  estados_bines_id INT(11) NOT NULL,
  fecha DATETIME NOT NULL,
  estado INT(11) NOT NULL DEFAULT 1,
  created_at TIMESTAMP NOT NULL DEFAULT current_timestamp(),
  updated_at TIMESTAMP NULL DEFAULT NULL,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ---------------------------------------------------------------------
-- PARTE 1b. Módulo Guías de despacho (= Entrega.zip / 02_script_guias.sql)
--           + estado propio para reproceso (20; antes el código usaba 18,
--           que el script 02 reserva para "Vacío (traspasado)")
-- ---------------------------------------------------------------------
ALTER TABLE contenedores
  ADD COLUMN IF NOT EXISTS procesos_id INT NULL AFTER recepciones_id;

INSERT IGNORE INTO estados_contenedores (id, nombre, fases_sistema_id, descripcion, estado) VALUES
 (18, 'Vacío (traspasado)', 4, 'Bin sin fruta después de un traspaso entre bins', 1),
 (20, 'En Reproceso', 2, 'Bin de origen tomado por un reproceso, pendiente de recalibrar', 1);

INSERT IGNORE INTO tipos_movimientos (id, nombre, efectos_inventario_id, descripcion, estado) VALUES
 (16, 'Reingreso por anulación de guía', 1,
  'Revierte la salida de packing cuando se anula una guía de despacho', 1);

CREATE TABLE IF NOT EXISTS tipos_salidas (
  id INT AUTO_INCREMENT PRIMARY KEY,
  nombre VARCHAR(50) NOT NULL,
  grupo_mezcla_requerido TINYINT NULL,
  requiere_destinatario TINYINT(1) NOT NULL DEFAULT 1,
  cobra_servicio TINYINT(1) NOT NULL DEFAULT 0,
  estado TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

INSERT INTO tipos_salidas (nombre, grupo_mezcla_requerido, requiere_destinatario, cobra_servicio)
SELECT * FROM (
  SELECT 'Venta' AS n, 1 AS g, 1 AS r, 0 AS c UNION ALL
  SELECT 'Venta Santiago',     1,    1, 0 UNION ALL
  SELECT 'Despacho',           NULL, 1, 0 UNION ALL
  SELECT 'Salida de servicio', 2,    1, 1 UNION ALL
  SELECT 'Merma / descarte',   NULL, 0, 0
) s
WHERE NOT EXISTS (SELECT 1 FROM tipos_salidas);

CREATE TABLE IF NOT EXISTS guias_despacho (
  id INT AUTO_INCREMENT PRIMARY KEY,
  numero INT NULL,
  tipos_salidas_id INT NOT NULL,
  personas_id BIGINT UNSIGNED NULL,
  fecha_guia DATE NOT NULL,
  transportista VARCHAR(100) NULL,
  patente VARCHAR(15) NULL,
  chofer VARCHAR(100) NULL,
  observaciones VARCHAR(500) NULL,
  estado ENUM('BORRADOR','EMITIDA','ANULADA') NOT NULL DEFAULT 'BORRADOR',
  facturada TINYINT(1) NOT NULL DEFAULT 0,
  advertencias VARCHAR(1000) NULL,
  motivo_anulacion VARCHAR(255) NULL,
  fecha_anulacion DATETIME NULL,
  users_id INT NOT NULL,
  fecha_emision DATETIME NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uq_numero (numero),
  KEY idx_estado (estado),
  KEY idx_persona (personas_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- Un renglón por bin; "vigente" impide que un bin esté en dos guías vigentes
CREATE TABLE IF NOT EXISTS guias_despacho_bins (
  id INT AUTO_INCREMENT PRIMARY KEY,
  guias_despacho_id INT NOT NULL,
  contenedores_id INT NOT NULL,
  kilos_brutos DECIMAL(10,2) NULL,
  tara DECIMAL(10,2) NULL,
  kilos_netos DECIMAL(10,2) NULL,
  estado_anterior_id INT NULL,
  vigente TINYINT NULL DEFAULT 1,
  UNIQUE KEY uq_bin_vigente (contenedores_id, vigente),
  KEY idx_guia (guias_despacho_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- Un renglón por bin y recepción: base del cobro y de los informes
CREATE TABLE IF NOT EXISTS guias_despacho_recepciones (
  id INT AUTO_INCREMENT PRIMARY KEY,
  guias_despacho_id INT NOT NULL,
  contenedores_id INT NOT NULL,
  recepciones_id INT NOT NULL,
  procesos_id INT NULL,
  kilos_netos DECIMAL(10,2) NOT NULL,
  productos_precios_id INT NULL,
  precio_aplicado INT NULL,
  valor_cobro DECIMAL(14,2) NULL,
  KEY idx_gdr_recepcion (recepciones_id),
  KEY idx_gdr_guia (guias_despacho_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

-- ---------------------------------------------------------------------
-- PARTE 2. Vistas: no contar como stock lo que está en Basurero o Salida
-- ---------------------------------------------------------------------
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

-- ---------------------------------------------------------------------
-- PARTE 3. Cuadratura de stock
--   Estados "vivos" de un bin: 1 Recepcionado, 2 En Proceso, 6/7 Cámara frío,
--   14/15 Maduración, 16 Re-pesaje.  Baja = estado 17 "Salida de Packing",
--   ubicación 13 "Salida", movimiento 15 "Salida de Packing" (igual que
--   ServicioGuias), con kilos_movimiento = -kilos_netos.
--   NO se tocan: Basurero (10), Fusión (19), Procesado (3/8) ni bins en
--   asignación de calibre/kilos (4/5), que no cuentan como stock.
-- ---------------------------------------------------------------------
START TRANSACTION;

-- 3.A Bins anteriores a diciembre que siguen "vivos" -> baja
DROP TEMPORARY TABLE IF EXISTS tmp_baja_bins;
CREATE TEMPORARY TABLE tmp_baja_bins AS
SELECT c.id, @fecha_baja AS fecha
FROM contenedores c
WHERE c.fecha_registro < @corte
  AND c.estados_contenedores_id IN (1,2,6,7,14,15,16)
  AND c.tipos_ubicaciones_id <> 10;

-- 3.B Bins de cualquier fecha que ya están en ubicación Salida (13) pero
--     quedaron con estado de cámara (6/7): se normalizan a 17. La fecha del
--     movimiento es la de su último traslado a Salida.
INSERT INTO tmp_baja_bins (id, fecha)
SELECT c.id,
       COALESCE((SELECT MAX(h.fecha_movimiento) FROM contenedores_historial h
                 WHERE h.contenedores_id = c.id AND h.tipos_ubicaciones_id = 13), @fecha_baja)
FROM contenedores c
WHERE c.tipos_ubicaciones_id = 13
  AND c.estados_contenedores_id IN (6,7)
  AND c.fecha_registro >= @corte;   -- las anteriores ya entraron en 3.A

INSERT INTO contenedores_historial
  (tipos_movimientos_id, tipos_contenedores_id, contenedores_id, tipos_ubicaciones_id,
   estados_contenedores_id, kilos_brutos, kilos_netos, kilos_movimiento, ciclo,
   numero_pesaje, fecha_movimiento, users_id, estado)
SELECT 15, c.tipos_contenedores_id, c.id, 13, 17, c.kilos_brutos, c.kilos_netos,
       -ROUND(c.kilos_netos, 2), c.ciclo, c.numero_pesaje, t.fecha, @usuario, 1
FROM contenedores c
JOIN tmp_baja_bins t ON t.id = c.id;

UPDATE contenedores c
JOIN tmp_baja_bins t ON t.id = c.id
SET c.estados_contenedores_id = 17,
    c.tipos_ubicaciones_id    = 13;

-- 3.C Pallets anteriores a diciembre en cámara (6) o maduración (14) -> baja
--     (mismo patrón que ucUbicacionPalletsDespacho: movimiento 2, estado 17, ubicación 13)
DROP TEMPORARY TABLE IF EXISTS tmp_baja_pallets;
CREATE TEMPORARY TABLE tmp_baja_pallets AS
SELECT p.id
FROM pallets p
WHERE p.fecha_registro < @corte
  AND p.estados_contenedores_id IN (6,7,14,15)
  AND p.tipos_ubicaciones_id <> 10;

INSERT INTO pallets_historial
  (tipos_movimientos_id, procesos_paletizado_id, pallets_id, tipos_contenedores_id,
   tipos_ubicaciones_id, kilos_netos, kilos_brutos, numero_cajas, capacidad,
   fecha_movimiento, estados_contenedores_id, estados_progresos_pallets_id, users_id, estado)
SELECT 2, p.procesos_paletizado_id, p.id, p.tipos_contenedores_id, 13, p.kilos_netos,
       p.kilos_brutos, p.numero_cajas, p.capacidad, @fecha_baja, 17,
       p.estados_progresos_pallets_id, @usuario, 1
FROM pallets p
JOIN tmp_baja_pallets t ON t.id = p.id;

UPDATE pallets p
JOIN tmp_baja_pallets t ON t.id = p.id
SET p.estados_contenedores_id = 17,
    p.tipos_ubicaciones_id    = 13,
    p.updated_at              = NOW();

-- ---------------------------------------------------------------------
-- PARTE 4. Composición inicial (cada bin con su única recepción),
--          mismo criterio que 01_script_bd.sql
-- ---------------------------------------------------------------------
INSERT INTO contenedores_composicion (contenedores_id, recepciones_id, kilos_netos)
SELECT c.id, c.recepciones_id, c.kilos_netos
FROM contenedores c
WHERE c.recepciones_id IS NOT NULL AND c.estado = 1
  AND NOT EXISTS (SELECT 1 FROM contenedores_composicion cc WHERE cc.contenedores_id = c.id);

COMMIT;

DROP TEMPORARY TABLE IF EXISTS tmp_baja_bins;
DROP TEMPORARY TABLE IF EXISTS tmp_baja_pallets;

-- ---------------------------------------------------------------------
-- PARTE 5. Triggers de composición (= Entrega.zip / 03_trigger_composicion.sql)
--   Red de seguridad para bins de servicio (frío, maduración) que no pasan
--   por calibrado:
--   * bin con kilos y SIN composición      -> crea 1 fila con su recepción
--   * bin con 1 fila y cambian sus kilos   -> la mantiene al día
--   * bin con 2 o más filas (mezcla)       -> no la toca
--   Van al final, después de la cuadratura y de la carga inicial.
--   CREATE OR REPLACE permite volver a ejecutar el script.
--   En phpMyAdmin: pestaña SQL, con el delimitador ";" (el DELIMITER de
--   abajo lo cambia solo para estos bloques).
-- ---------------------------------------------------------------------
DELIMITER $$

CREATE OR REPLACE TRIGGER trg_contenedores_comp_ins
AFTER INSERT ON contenedores
FOR EACH ROW
BEGIN
  IF NEW.recepciones_id IS NOT NULL AND NEW.kilos_netos > 0 THEN
    INSERT INTO contenedores_composicion (contenedores_id, recepciones_id, kilos_netos)
    SELECT NEW.id, NEW.recepciones_id, ROUND(NEW.kilos_netos, 2)
    FROM DUAL
    WHERE NOT EXISTS (SELECT 1 FROM contenedores_composicion WHERE contenedores_id = NEW.id);
  END IF;
END$$

CREATE OR REPLACE TRIGGER trg_contenedores_comp_upd
AFTER UPDATE ON contenedores
FOR EACH ROW
BEGIN
  DECLARE n INT DEFAULT 0;

  IF NEW.recepciones_id IS NOT NULL THEN
    SELECT COUNT(*) INTO n FROM contenedores_composicion WHERE contenedores_id = NEW.id;

    IF n = 0 THEN
      IF NEW.kilos_netos > 0 THEN
        INSERT INTO contenedores_composicion (contenedores_id, recepciones_id, kilos_netos)
        VALUES (NEW.id, NEW.recepciones_id, ROUND(NEW.kilos_netos, 2));
      END IF;
    ELSEIF n = 1 AND NEW.kilos_netos <> OLD.kilos_netos THEN
      UPDATE contenedores_composicion
         SET kilos_netos = ROUND(NEW.kilos_netos, 2)
       WHERE contenedores_id = NEW.id;
    END IF;
  END IF;
END$$

DELIMITER ;

-- ---------------------------------------------------------------------
-- VERIFICACIÓN (solo lectura)
-- ---------------------------------------------------------------------
-- Debe devolver 0 filas: stock vivo anterior a diciembre
SELECT 'bins vivos antes de dic' AS control, COUNT(*) AS n FROM contenedores
 WHERE fecha_registro < @corte AND estados_contenedores_id IN (1,2,6,7,14,15,16) AND tipos_ubicaciones_id <> 10
UNION ALL
SELECT 'pallets vivos antes de dic', COUNT(*) FROM pallets
 WHERE fecha_registro < @corte AND estados_contenedores_id IN (6,7,14,15) AND tipos_ubicaciones_id <> 10
UNION ALL
SELECT 'bins en Salida con estado de camara', COUNT(*) FROM contenedores
 WHERE tipos_ubicaciones_id = 13 AND estados_contenedores_id IN (6,7);

SELECT * FROM vw_dashboard_general;
SELECT id_ubicacion, Nombre_Ubicacion, Kilos_Totales, Cantidad_Bins FROM vw_tarjetas_inventario;
