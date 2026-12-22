Imports MySql.Data.MySqlClient

' =====================================================================
' CONSULTAS DE LA PANTALLA "HISTORIAL DE BIN" (solo lectura)
' =====================================================================
Public Class RepositorioHistorialBin

    Private Shared Function Tabla(sql As String, binId As Integer) As DataTable
        Dim dt As New DataTable()
        Try
            ConexionBD.Abrir()
            Using cmd As New MySqlCommand(sql, ConexionBD.conexion)
                cmd.Parameters.AddWithValue("@id", binId)
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        Finally
            ConexionBD.Cerrar()
        End Try
        Return dt
    End Function

    ' Datos actuales del bin (Nothing si no existe)
    Public Shared Function Cabecera(binId As Integer) As DataRow
        Dim dt = Tabla(
            "SELECT c.id, p.nombre AS producto, v.nombre AS variedad, " &
            "CONCAT(ca.nombre, ' (', ca.numero, ')') AS calibre, t.nombre AS tipo_contenedor, t.tara, " &
            "u.nombre AS ubicacion, e.nombre AS estado_nombre, c.estados_contenedores_id AS estado_id, " &
            "c.estado AS activo, c.kilos_brutos, c.kilos_netos, c.ciclo, c.etiqueta_ciclo, " &
            "c.fecha_registro, c.hora_registro, c.recepciones_id " &
            "FROM contenedores c " &
            "LEFT JOIN productos p ON p.id = c.productos_id " &
            "LEFT JOIN variedades v ON v.id = c.variedades_id " &
            "LEFT JOIN calibres ca ON ca.id = c.calibres_id " &
            "LEFT JOIN tipos_contenedores t ON t.id = c.tipos_contenedores_id " &
            "LEFT JOIN tipos_ubicaciones u ON u.id = c.tipos_ubicaciones_id " &
            "LEFT JOIN estados_contenedores e ON e.id = c.estados_contenedores_id " &
            "WHERE c.id = @id", binId)
        Return If(dt.Rows.Count = 0, Nothing, dt.Rows(0))
    End Function

    ' Movimientos en orden cronológico. "detalle" indica con qué bin se hizo
    ' el traspaso (tabla movimientos_fruta) o con qué guía salió / volvió.
    Public Shared Function Movimientos(binId As Integer) As DataTable
        Return Tabla(
            "SELECT DATE_FORMAT(h.fecha_movimiento, '%d-%m-%Y %H:%i') AS fecha, h.tipos_movimientos_id AS tipo_id, " &
            "TRIM(tm.nombre) AS movimiento, h.kilos_movimiento AS kilos, " &
            "h.kilos_brutos AS bruto, h.kilos_netos AS neto, " &
            "u.nombre AS ubicacion, e.nombre AS estado, us.name AS usuario, " &
            "CASE h.tipos_movimientos_id " &
            " WHEN 5 THEN (SELECT CONCAT('Desde bin #', mf.contenedor_origen_id) FROM movimientos_fruta mf " &
            "   WHERE mf.tipo = 'TRASVASE' AND mf.contenedor_destino_id = h.contenedores_id " &
            "     AND mf.kilos_netos = ABS(h.kilos_movimiento) " &
            "   ORDER BY ABS(TIMESTAMPDIFF(SECOND, mf.fecha_movimiento, h.fecha_movimiento)) LIMIT 1) " &
            " WHEN 6 THEN (SELECT CONCAT('Hacia bin #', mf.contenedor_destino_id) FROM movimientos_fruta mf " &
            "   WHERE mf.tipo = 'TRASVASE' AND mf.contenedor_origen_id = h.contenedores_id " &
            "     AND mf.kilos_netos = ABS(h.kilos_movimiento) " &
            "   ORDER BY ABS(TIMESTAMPDIFF(SECOND, mf.fecha_movimiento, h.fecha_movimiento)) LIMIT 1) " &
            " WHEN 15 THEN (SELECT CONCAT('Guía N° ', g.numero) FROM guias_despacho_bins gb " &
            "   JOIN guias_despacho g ON g.id = gb.guias_despacho_id " &
            "   WHERE gb.contenedores_id = h.contenedores_id AND g.fecha_emision IS NOT NULL " &
            "   ORDER BY ABS(TIMESTAMPDIFF(SECOND, g.fecha_emision, h.fecha_movimiento)) LIMIT 1) " &
            " WHEN 16 THEN (SELECT CONCAT('Anulación guía N° ', g.numero) FROM guias_despacho_bins gb " &
            "   JOIN guias_despacho g ON g.id = gb.guias_despacho_id " &
            "   WHERE gb.contenedores_id = h.contenedores_id AND g.fecha_anulacion IS NOT NULL " &
            "   ORDER BY ABS(TIMESTAMPDIFF(SECOND, g.fecha_anulacion, h.fecha_movimiento)) LIMIT 1) " &
            " ELSE NULL END AS detalle " &
            "FROM contenedores_historial h " &
            "LEFT JOIN tipos_movimientos tm ON tm.id = h.tipos_movimientos_id " &
            "LEFT JOIN tipos_ubicaciones u ON u.id = h.tipos_ubicaciones_id " &
            "LEFT JOIN estados_contenedores e ON e.id = h.estados_contenedores_id " &
            "LEFT JOIN users us ON us.id = h.users_id " &
            "WHERE h.contenedores_id = @id " &
            "ORDER BY h.fecha_movimiento, h.id", binId)
    End Function

    ' De qué recepciones viene la fruta que tiene hoy
    Public Shared Function Composicion(binId As Integer) As DataTable
        Return Tabla(
            "SELECT cc.recepciones_id AS recepcion, DATE_FORMAT(r.fecha, '%d-%m-%Y') AS fecha, tr.tipo AS tipo_recepcion, " &
            "pe.nombre AS productor, cc.kilos_netos AS kilos " &
            "FROM contenedores_composicion cc " &
            "LEFT JOIN recepciones r ON r.id = cc.recepciones_id " &
            "LEFT JOIN tipos_recepciones tr ON tr.id = r.tipos_recepciones_id " &
            "LEFT JOIN personas pe ON pe.id = r.personas_id " &
            "WHERE cc.contenedores_id = @id AND cc.kilos_netos > 0 " &
            "ORDER BY cc.recepciones_id", binId)
    End Function

    ' Guías en que estuvo (borrador, emitida o anulada)
    Public Shared Function Guias(binId As Integer) As DataTable
        Return Tabla(
            "SELECT g.id AS guia_id, g.numero, g.estado, ts.nombre AS tipo_salida, DATE_FORMAT(g.fecha_guia, '%d-%m-%Y') AS fecha_guia, " &
            "pe.nombre AS destinatario, IF(g.estado = 'BORRADOR', c.kilos_netos, gb.kilos_netos) AS kilos, " &
            "DATE_FORMAT(g.fecha_emision, '%d-%m-%Y %H:%i') AS fecha_emision, " &
            "DATE_FORMAT(g.fecha_anulacion, '%d-%m-%Y %H:%i') AS fecha_anulacion " &
            "FROM guias_despacho_bins gb " &
            "JOIN guias_despacho g ON g.id = gb.guias_despacho_id " &
            "JOIN contenedores c ON c.id = gb.contenedores_id " &
            "LEFT JOIN tipos_salidas ts ON ts.id = g.tipos_salidas_id " &
            "LEFT JOIN personas pe ON pe.id = g.personas_id " &
            "WHERE gb.contenedores_id = @id " &
            "ORDER BY g.id", binId)
    End Function

End Class
