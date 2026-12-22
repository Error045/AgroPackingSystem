-- =====================================================================
-- 2026-12-22 · Guías internas (tipo de salida "Repesaje")
--
-- tipos_salidas.saca_inventario:
--   1 = al emitir la guía los bins salen del packing (venta, despacho...)
--   0 = guía interna: al emitirla solo se congelan los kilos y los bins
--       siguen en el inventario
--
-- Se puede ejecutar más de una vez.
-- Ejecutar en cada base que use el sistema (local y servidor).
-- =====================================================================

SET @existe := (
    SELECT COUNT(*) FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'tipos_salidas'
      AND COLUMN_NAME = 'saca_inventario'
);

SET @sql := IF(@existe = 0,
    'ALTER TABLE tipos_salidas ADD COLUMN saca_inventario TINYINT(1) NOT NULL DEFAULT 1 AFTER cobra_servicio',
    'SELECT ''saca_inventario ya existe'' AS aviso');

PREPARE st FROM @sql;
EXECUTE st;
DEALLOCATE PREPARE st;

INSERT INTO tipos_salidas (nombre, grupo_mezcla_requerido, requiere_destinatario, cobra_servicio, saca_inventario, estado)
SELECT 'Repesaje', NULL, 0, 0, 0, 1 FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM tipos_salidas WHERE nombre = 'Repesaje');
