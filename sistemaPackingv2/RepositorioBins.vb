Imports MySql.Data.MySqlClient
Imports System.Linq

' =====================================================================
' ACCESO A DATOS. Sin pantallas, sin MessageBox.
' Los métodos con "trx" se usan DENTRO de una transacción abierta.
' =====================================================================
Public Class RepositorioBins

    ' ------------------------------------------------------------------
    ' Lee y BLOQUEA un bin (FOR UPDATE) con su composición
    ' ------------------------------------------------------------------
    Public Shared Function LeerBin(id As Integer, trx As MySqlTransaction) As BinInfo
        Dim bin As BinInfo = Nothing

        Dim sql = "SELECT c.id, c.productos_id, c.variedades_id, c.calibres_id, " &
                  "c.tipos_contenedores_id, c.tipos_ubicaciones_id, c.estados_contenedores_id, " &
                  "c.ciclo, c.estado, c.kilos_netos, c.kilos_brutos, t.tara " &
                  "FROM contenedores c " &
                  "JOIN tipos_contenedores t ON t.id = c.tipos_contenedores_id " &
                  "WHERE c.id = @id FOR UPDATE"
        Using cmd As New MySqlCommand(sql, ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@id", id)
            Using rd = cmd.ExecuteReader()
                If rd.Read() Then
                    bin = New BinInfo With {
                        .Id = Convert.ToInt32(rd("id")),
                        .ProductoId = Convert.ToInt32(rd("productos_id")),
                        .VariedadId = Convert.ToInt32(rd("variedades_id")),
                        .CalibreId = Convert.ToInt32(rd("calibres_id")),
                        .TipoContenedorId = Convert.ToInt32(rd("tipos_contenedores_id")),
                        .UbicacionId = Convert.ToInt32(rd("tipos_ubicaciones_id")),
                        .EstadoId = Convert.ToInt32(rd("estados_contenedores_id")),
                        .Ciclo = Convert.ToInt32(rd("ciclo")),
                        .Activo = IsDBNull(rd("estado")) OrElse Convert.ToInt32(rd("estado")) = 1,
                        .Neto = Convert.ToDecimal(rd("kilos_netos")),
                        .Bruto = Convert.ToDecimal(rd("kilos_brutos")),
                        .Tara = Convert.ToDecimal(rd("tara"))
                    }
                End If
            End Using
        End Using
        If bin Is Nothing Then Throw New Exception($"El bin {id} no existe.")

        ' Solo filas con kilos: una fila en 0 no debe bloquear mezclas futuras
        Dim sqlComp = "SELECT cc.recepciones_id, e.personas_id, tr.grupo_mezcla, " &
                      "tr.mezcla_solo_mismo_dueno, cc.kilos_netos " &
                      "FROM contenedores_composicion cc " &
                      "JOIN recepciones e ON e.id = cc.recepciones_id " &
                      "JOIN tipos_recepciones tr ON tr.id = e.tipos_recepciones_id " &
                      "WHERE cc.contenedores_id = @id AND cc.kilos_netos > 0"
        Using cmd As New MySqlCommand(sqlComp, ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@id", id)
            Using rd = cmd.ExecuteReader()
                While rd.Read()
                    bin.Composicion.Add(New ComposicionItem With {
                        .RecepcionId = Convert.ToInt32(rd("recepciones_id")),
                        .PersonaId = Convert.ToInt32(rd("personas_id")),
                        .GrupoMezcla = Convert.ToInt32(rd("grupo_mezcla")),
                        .SoloMismoDueno = Convert.ToInt32(rd("mezcla_solo_mismo_dueno")) = 1,
                        .Kilos = Convert.ToDecimal(rd("kilos_netos"))
                    })
                End While
            End Using
        End Using

        Return bin
    End Function

    ' ------------------------------------------------------------------
    ' Datos para mostrar en pantalla (sin bloqueo). Devuelve Nothing si no existe.
    ' ------------------------------------------------------------------
    Public Shared Function ObtenerResumen(id As Integer) As ResumenBin
        Dim sql = "SELECT c.id, p.nombre AS producto, v.nombre AS variedad, " &
                  "ca.id AS calibre_id, ca.nombre AS calibre, ca.numero AS calibre_numero, " &
                  "u.nombre AS ubicacion, e.nombre AS estado_nombre, c.estados_contenedores_id AS estado_id, c.ciclo, c.estado, " &
                  "c.kilos_brutos, c.kilos_netos, t.tara, t.nombre AS tipo_nombre, t.capacidad " &
                  "FROM contenedores c " &
                  "JOIN productos p ON p.id = c.productos_id " &
                  "JOIN variedades v ON v.id = c.variedades_id " &
                  "JOIN calibres ca ON ca.id = c.calibres_id " &
                  "JOIN tipos_ubicaciones u ON u.id = c.tipos_ubicaciones_id " &
                  "JOIN estados_contenedores e ON e.id = c.estados_contenedores_id " &
                  "JOIN tipos_contenedores t ON t.id = c.tipos_contenedores_id " &
                  "WHERE c.id = @id"
        Dim dt As New DataTable()
        Try
            ConexionBD.Abrir()
            Using cmd As New MySqlCommand(sql, ConexionBD.conexion)
                cmd.Parameters.AddWithValue("@id", id)
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        Finally
            ConexionBD.Cerrar()
        End Try

        If dt.Rows.Count = 0 Then Return Nothing
        Dim r = dt.Rows(0)
        Return New ResumenBin With {
            .Id = Convert.ToInt32(r("id")),
            .Producto = r("producto").ToString(),
            .Variedad = r("variedad").ToString(),
            .CalibreId = Convert.ToInt32(r("calibre_id")),
            .Calibre = r("calibre").ToString() & " (" & r("calibre_numero").ToString() & ")",
            .Ubicacion = r("ubicacion").ToString(),
            .Estado = r("estado_nombre").ToString(),
            .EstadoId = Convert.ToInt32(r("estado_id")),
            .Ciclo = Convert.ToInt32(r("ciclo")),
            .Activo = IsDBNull(r("estado")) OrElse Convert.ToInt32(r("estado")) = 1,
            .Bruto = Convert.ToDecimal(r("kilos_brutos")),
            .Neto = Convert.ToDecimal(r("kilos_netos")),
            .Tara = Convert.ToDecimal(r("tara")),
            .TipoContenedor = r("tipo_nombre").ToString(),
            .Capacidad = Convert.ToDecimal(r("capacidad"))
        }
    End Function

    ' ------------------------------------------------------------------
    ' Cámaras con su disponibilidad (regla común en OcupacionUbicaciones.vb)
    ' ------------------------------------------------------------------
    Public Shared Function ListarUbicaciones() As DataTable
        Dim sql = "SELECT u.id, u.funciones_id, " & OcupacionUbicaciones.ColumnaNombre("u", "c") & " AS DisplayName " &
                  "FROM tipos_ubicaciones u " &
                  "LEFT JOIN " & OcupacionUbicaciones.SubconsultaOcupados() & " c ON u.id = c.tipos_ubicaciones_id " &
                  "WHERE u.estado = 1 AND u.id <> 1 ORDER BY u.nombre"
        Dim dt As New DataTable()
        Try
            ConexionBD.Abrir()
            Using da As New MySqlDataAdapter(sql, ConexionBD.conexion)
                da.Fill(dt)
            End Using
        Finally
            ConexionBD.Cerrar()
        End Try
        Return dt
    End Function

    ' ------------------------------------------------------------------
    ' Escrituras (dentro de transacción)
    ' ------------------------------------------------------------------
    Public Shared Sub ActualizarKilos(bin As BinInfo, trx As MySqlTransaction)
        Using cmd As New MySqlCommand(
            "UPDATE contenedores SET kilos_brutos=@b, kilos_netos=@n, estados_contenedores_id=@e " &
            "WHERE id=@id", ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@b", bin.Bruto)
            cmd.Parameters.AddWithValue("@n", bin.Neto)
            cmd.Parameters.AddWithValue("@e", bin.EstadoId)
            cmd.Parameters.AddWithValue("@id", bin.Id)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ' Guarda el estado RESULTANTE del bin y el delta del movimiento.
    ' Llamar DESPUÉS de actualizar los valores en "bin".
    Public Shared Sub InsertarHistorial(bin As BinInfo, tipoMovimientoId As Integer,
                                        delta As Decimal, idUsuario As Integer,
                                        trx As MySqlTransaction)
        Dim sql = "INSERT INTO contenedores_historial (tipos_movimientos_id, tipos_contenedores_id, " &
                  "contenedores_id, tipos_ubicaciones_id, estados_contenedores_id, kilos_brutos, " &
                  "kilos_netos, kilos_movimiento, ciclo, fecha_movimiento, users_id) " &
                  "VALUES (@tipo, @cont, @id, @ubi, @est, @b, @n, @delta, @ciclo, NOW(), @user)"
        Using cmd As New MySqlCommand(sql, ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@tipo", tipoMovimientoId)
            cmd.Parameters.AddWithValue("@cont", bin.TipoContenedorId)
            cmd.Parameters.AddWithValue("@id", bin.Id)
            cmd.Parameters.AddWithValue("@ubi", bin.UbicacionId)
            cmd.Parameters.AddWithValue("@est", bin.EstadoId)
            cmd.Parameters.AddWithValue("@b", bin.Bruto)
            cmd.Parameters.AddWithValue("@n", bin.Neto)
            cmd.Parameters.AddWithValue("@delta", delta)
            cmd.Parameters.AddWithValue("@ciclo", bin.Ciclo)
            cmd.Parameters.AddWithValue("@user", idUsuario)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ' Escala la composición proporcionalmente (repesaje) y corrige el redondeo
    Public Shared Sub EscalarComposicion(idBin As Integer, netoAnterior As Decimal,
                                         netoNuevo As Decimal, trx As MySqlTransaction)
        If netoAnterior <= 0 Then Return
        Using cmd As New MySqlCommand(
            "UPDATE contenedores_composicion SET kilos_netos = ROUND(kilos_netos * @f, 2) " &
            "WHERE contenedores_id = @id", ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@f", netoNuevo / netoAnterior)
            cmd.Parameters.AddWithValue("@id", idBin)
            cmd.ExecuteNonQuery()
        End Using
        ForzarTotalComposicion(idBin, netoNuevo, trx)
    End Sub

    ' Suma/resta la diferencia de redondeo en la fila de mayor cantidad
    ' para que la composición coincida exactamente con el neto del bin
    Public Shared Sub ForzarTotalComposicion(idBin As Integer, netoObjetivo As Decimal,
                                             trx As MySqlTransaction)
        Dim sql = "UPDATE contenedores_composicion " &
                  "SET kilos_netos = kilos_netos + (@obj - (SELECT s FROM (" &
                  "    SELECT IFNULL(SUM(kilos_netos), 0) AS s FROM contenedores_composicion " &
                  "    WHERE contenedores_id = @id) x)) " &
                  "WHERE contenedores_id = @id ORDER BY kilos_netos DESC LIMIT 1"
        Using cmd As New MySqlCommand(sql, ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@obj", netoObjetivo)
            cmd.Parameters.AddWithValue("@id", idBin)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    ' ------------------------------------------------------------------
    ' Crea la composición de un bin NUEVO (al ubicarlo por primera vez).
    ' Repartido entre las recepciones del proceso de donde salió.
    ' Es idempotente: si ya tenía composición, la reemplaza.
    ' ------------------------------------------------------------------
    Public Shared Sub CrearComposicionBinNuevo(idBin As Integer, idProceso As Integer,
                                               neto As Decimal, trx As MySqlTransaction)
        Using cmd As New MySqlCommand(
            "DELETE FROM contenedores_composicion WHERE contenedores_id = @id", ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@id", idBin)
            cmd.ExecuteNonQuery()
        End Using
        If neto <= 0 Then Return

        ' 1. Recepciones del proceso (si no hay proceso, la propia del bin)
        Dim recepciones As New List(Of Integer)
        If idProceso > 0 Then
            Using cmd As New MySqlCommand(
                "SELECT recepciones_id FROM procesos_recepciones WHERE procesos_id = @p AND estado = 1 " &
                "ORDER BY recepciones_id", ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@p", idProceso)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        recepciones.Add(Convert.ToInt32(rd("recepciones_id")))
                    End While
                End Using
            End Using
        End If
        If recepciones.Count = 0 Then
            Using cmd As New MySqlCommand(
                "SELECT recepciones_id FROM contenedores WHERE id = @id", ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@id", idBin)
                Dim r = cmd.ExecuteScalar()
                If r IsNot Nothing AndAlso Not IsDBNull(r) Then recepciones.Add(Convert.ToInt32(r))
            End Using
        End If
        If recepciones.Count = 0 Then Return

        ' 2. Pesos para el reparto: kilos recibidos por recepción.
        '    SUPUESTO A CONFIRMAR: los bins recibidos están en contenedores con estados 1, 2 o 3.
        Dim pesos As New Dictionary(Of Integer, Decimal)
        For Each r In recepciones
            Using cmd As New MySqlCommand(
                "SELECT IFNULL(SUM(kilos_netos), 0) FROM contenedores " &
                "WHERE recepciones_id = @r AND estados_contenedores_id IN (1, 2, 3)", ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@r", r)
                pesos(r) = Convert.ToDecimal(cmd.ExecuteScalar())
            End Using
        Next
        Dim totalPeso = pesos.Values.Sum()

        ' 3. Reparto proporcional (si no hay pesos: partes iguales). El último absorbe el redondeo.
        Dim restante As Decimal = neto
        For i As Integer = 0 To recepciones.Count - 1
            Dim r = recepciones(i)
            Dim kilos As Decimal
            If i = recepciones.Count - 1 Then
                kilos = restante
            ElseIf totalPeso > 0 Then
                kilos = Math.Round(neto * pesos(r) / totalPeso, 2)
            Else
                kilos = Math.Round(neto / recepciones.Count, 2)
            End If
            restante -= kilos
            If kilos <= 0 Then Continue For

            Using cmd As New MySqlCommand(
                "INSERT INTO contenedores_composicion (contenedores_id, recepciones_id, kilos_netos) " &
                "VALUES (@b, @r, @k) ON DUPLICATE KEY UPDATE kilos_netos = VALUES(kilos_netos)",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@b", idBin)
                cmd.Parameters.AddWithValue("@r", r)
                cmd.Parameters.AddWithValue("@k", kilos)
                cmd.ExecuteNonQuery()
            End Using
        Next
    End Sub

End Class
