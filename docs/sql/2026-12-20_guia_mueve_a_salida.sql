-- =====================================================================
-- 2026-12-20 · La guía de despacho mueve los bins a la ubicación "Salida"
--
-- Al EMITIR una guía, cada bin pasa a la ubicación Salida (funciones_id = 8)
-- y a estado 17 "Salida de Packing". Para que ANULAR lo devuelva a la cámara
-- donde estaba, se guarda su ubicación anterior en guias_despacho_bins.
--
-- Se puede ejecutar más de una vez (no falla si la columna ya existe).
-- Ejecutar en cada base que use el sistema (local y servidor).
-- =====================================================================

SET @existe := (
    SELECT COUNT(*) FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'guias_despacho_bins'
      AND COLUMN_NAME = 'ubicacion_anterior_id'
);

SET @sql := IF(@existe = 0,
    'ALTER TABLE guias_despacho_bins ADD COLUMN ubicacion_anterior_id BIGINT(20) UNSIGNED NULL AFTER estado_anterior_id',
    'SELECT ''ubicacion_anterior_id ya existe'' AS aviso');

PREPARE st FROM @sql;
EXECUTE st;
DEALLOCATE PREPARE st;
