Imports MySql.Data.MySqlClient
Imports System.Linq

' =====================================================================
' SERVICIO DE MOVIMIENTOS. Cada método es UNA transacción completa.
' No muestra MessageBox: lanza excepciones y la pantalla decide qué mostrar.
' =====================================================================
Public Class ServicioMovimientos

    Private Shared ReadOnly _reglas As IReglaMovimiento() = New IReglaMovimiento() {
        New ReglaBinActivo(),
        New ReglaMismoProductoVariedad(),
        New ReglaMismoCalibre(),
        New ReglaGrupoMezcla(),
        New ReglaMismoDueno(),
        New ReglaTrazabilidadCompleta(),
        New ReglaKilosDisponibles(),
        New ReglaOrigenQuedaVacio()
    }

    Private Shared Function EvaluarReglas(ctx As ContextoMovimiento) As List(Of ResultadoRegla)
        Dim lista As New List(Of ResultadoRegla)
        For Each regla In _reglas
            Dim res = regla.Evaluar(ctx)
            If res.Severidad <> Severidad.Ok Then lista.Add(res)
        Next
        Return lista
    End Function

    ' Bloquea siempre en el mismo orden (id menor primero) para evitar deadlocks
    Private Shared Sub CargarPar(idOrigen As Integer, idDestino As Integer, trx As MySqlTransaction,
                                 ByRef origen As BinInfo, ByRef destino As BinInfo)
        Dim primero = Math.Min(idOrigen, idDestino)
        Dim segundo = Math.Max(idOrigen, idDestino)
        Dim a = RepositorioBins.LeerBin(primero, trx)
        Dim b = RepositorioBins.LeerBin(segundo, trx)
        origen = If(a.Id = idOrigen, a, b)
        destino = If(a.Id = idDestino, a, b)
    End Sub

    ' ==================================================================
    ' 1. REPESAR. Devuelve la merma en kg netos (positivo = perdió peso)
    ' ==================================================================
    Public Shared Function Repesar(idBin As Integer, brutoNuevo As Decimal, idUsuario As Integer) As Decimal
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            Dim bin = RepositorioBins.LeerBin(idBin, trx)
            If Not bin.Activo Then Throw New Exception("El bin está inactivo.")
            If bin.EstadoId = EstadoDespachado Then Throw New Exception("El bin figura como despachado (Salida de Packing).")

            Dim netoAnterior = bin.Neto
            If netoAnterior <= 0 Then
                Throw New Exception("El bin está vacío. Para ponerle fruta use un traspaso o un ingreso de recepción.")
            End If

            Dim netoNuevo = brutoNuevo - bin.Tara
            If netoNuevo <= 0 Then Throw New Exception("El peso ingresado es menor o igual a la tara del envase.")

            Dim merma = netoAnterior - netoNuevo   ' > 0 pierde peso, < 0 gana peso

            Dim tipoMovimientoId As Integer = CInt(TipoMov.MermaReajuste)
            If merma < 0 Then
                If TipoGananciaPeso = 0 Then
                    Throw New Exception($"El bin pesa {-merma:N2} kg MÁS que lo registrado. " &
                                        "Aún no hay un tipo de movimiento definido para ganancia de peso.")
                End If
                tipoMovimientoId = TipoGananciaPeso
            End If

            bin.Bruto = brutoNuevo
            bin.Neto = netoNuevo

            RepositorioBins.ActualizarKilos(bin, trx)
            RepositorioBins.EscalarComposicion(idBin, netoAnterior, netoNuevo, trx)
            If merma <> 0 Then
                RepositorioBins.InsertarHistorial(bin, tipoMovimientoId, -merma, idUsuario, trx)
            End If

            trx.Commit()
            Return merma
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Function

    ' ==================================================================
    ' 2. PREVISUALIZAR un traspaso (no guarda nada)
    ' ==================================================================
    Public Shared Function Previsualizar(idOrigen As Integer, idDestino As Integer,
                                         kilos As Decimal) As List(Of ResultadoRegla)
        If idOrigen = idDestino Then
            Return New List(Of ResultadoRegla) From {
                ResultadoRegla.Bloquear("El bin origen y el destino son el mismo.")}
        End If

        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()
            Dim origen As BinInfo = Nothing
            Dim destino As BinInfo = Nothing
            CargarPar(idOrigen, idDestino, trx, origen, destino)
            Return EvaluarReglas(New ContextoMovimiento With {
                .Origen = origen, .Destino = destino, .Kilos = kilos})
        Finally
            trx?.Rollback()   ' solo lectura: no se guarda nada
            ConexionBD.Cerrar()
        End Try
    End Function

    ' ==================================================================
    ' 3. TRASVASAR kilos netos de un bin a otro
    ' ==================================================================
    Public Shared Sub Trasvasar(idOrigen As Integer, idDestino As Integer, kilos As Decimal,
                                idUsuario As Integer, Optional advertenciasAceptadas As String = Nothing)
        If idOrigen = idDestino Then Throw New Exception("El bin origen y el destino son el mismo.")

        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            Dim origen As BinInfo = Nothing
            Dim destino As BinInfo = Nothing
            CargarPar(idOrigen, idDestino, trx, origen, destino)

            ' Las reglas se evalúan con los bins ya bloqueados
            Dim resultados = EvaluarReglas(New ContextoMovimiento With {
                .Origen = origen, .Destino = destino, .Kilos = kilos})
            Dim bloqueos = resultados.Where(Function(r) r.Severidad = Severidad.Bloqueo).ToList()
            If bloqueos.Count > 0 Then
                Throw New Exception(String.Join(vbCrLf, bloqueos.Select(Function(b) b.Mensaje)))
            End If

            ' --- Composición: sale proporcional del origen y entra al destino ---
            Dim totalComp = origen.Composicion.Sum(Function(c) c.Kilos)
            Dim restante As Decimal = kilos
            For i As Integer = 0 To origen.Composicion.Count - 1
                Dim c = origen.Composicion(i)
                Dim aporte As Decimal
                If i = origen.Composicion.Count - 1 Then
                    aporte = restante
                Else
                    aporte = Math.Round(c.Kilos / totalComp * kilos, 2)
                End If
                aporte = Math.Min(aporte, c.Kilos)
                restante -= aporte
                If aporte <= 0 Then Continue For

                Using cmd As New MySqlCommand(
                    "UPDATE contenedores_composicion SET kilos_netos = kilos_netos - @k " &
                    "WHERE contenedores_id = @o AND recepciones_id = @r", ConexionBD.conexion, trx)
                    cmd.Parameters.AddWithValue("@k", aporte)
                    cmd.Parameters.AddWithValue("@o", idOrigen)
                    cmd.Parameters.AddWithValue("@r", c.RecepcionId)
                    cmd.ExecuteNonQuery()
                End Using
                Using cmd As New MySqlCommand(
                    "INSERT INTO contenedores_composicion (contenedores_id, recepciones_id, kilos_netos) " &
                    "VALUES (@d, @r, @k) " &
                    "ON DUPLICATE KEY UPDATE kilos_netos = kilos_netos + VALUES(kilos_netos)",
                    ConexionBD.conexion, trx)
                    cmd.Parameters.AddWithValue("@d", idDestino)
                    cmd.Parameters.AddWithValue("@r", c.RecepcionId)
                    cmd.Parameters.AddWithValue("@k", aporte)
                    cmd.ExecuteNonQuery()
                End Using
            Next

            ' --- Nuevos kilos de cada bin (bruto = neto + tara) ---
            origen.Neto -= kilos
            origen.Bruto = origen.Neto + origen.Tara
            destino.Neto += kilos
            destino.Bruto = destino.Neto + destino.Tara

            ' Limpia filas en cero y deja la composición igual al neto
            Using cmd As New MySqlCommand(
                "DELETE FROM contenedores_composicion WHERE contenedores_id = @o AND kilos_netos <= 0",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@o", idOrigen)
                cmd.ExecuteNonQuery()
            End Using
            RepositorioBins.ForzarTotalComposicion(idOrigen, origen.Neto, trx)
            RepositorioBins.ForzarTotalComposicion(idDestino, destino.Neto, trx)

            ' --- Estados (solo si configuraste EstadoVacio) ---
            If EstadoVacio > 0 Then
                If origen.Neto <= 0.01D Then origen.EstadoId = EstadoVacio
                If destino.EstadoId = EstadoVacio Then destino.EstadoId = EstadoConFruta
            End If

            RepositorioBins.ActualizarKilos(origen, trx)
            RepositorioBins.ActualizarKilos(destino, trx)

            ' --- Registro del movimiento e historial (6 = salida, 5 = entrada) ---
            Using cmd As New MySqlCommand(
                "INSERT INTO movimientos_fruta (tipo, contenedor_origen_id, contenedor_destino_id, " &
                "kilos_netos, advertencias, users_id) " &
                "VALUES ('TRASVASE', @o, @d, @k, @adv, @u)", ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@o", idOrigen)
                cmd.Parameters.AddWithValue("@d", idDestino)
                cmd.Parameters.AddWithValue("@k", kilos)
                cmd.Parameters.AddWithValue("@adv", If(advertenciasAceptadas Is Nothing,
                                                       CObj(DBNull.Value), CObj(advertenciasAceptadas)))
                cmd.Parameters.AddWithValue("@u", idUsuario)
                cmd.ExecuteNonQuery()
            End Using
            RepositorioBins.InsertarHistorial(origen, CInt(TipoMov.SalidaConsolidacion), -kilos, idUsuario, trx)
            RepositorioBins.InsertarHistorial(destino, CInt(TipoMov.EntradaConsolidacion), kilos, idUsuario, trx)

            trx.Commit()
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

    ' ==================================================================
    ' 4. CAMBIAR UBICACIÓN. El estado del bin acompaña a la ubicación:
    '      cámara de frío -> 6, maduración -> 14, Salida -> 17 (Salida de Packing).
    '    Movimiento 3 = Traslado Interno; a la Salida, movimiento 15 = Salida de Packing.
    ' ==================================================================
    Public Shared Function EstadoParaUbicacion(funcionUbicacion As Integer, estadoActual As Integer) As Integer
        Select Case funcionUbicacion
            Case FuncionCamaraFrio : Return EstadoCamaraFrio
            Case FuncionCamaraMaduracion : Return EstadoCamaraMaduracion
            Case FuncionSalida : Return EstadoDespachado
            Case Else : Return estadoActual   ' patios, basurero: se mantiene
        End Select
    End Function

    Public Shared Sub CambiarUbicacion(idBin As Integer, idUbicacion As Integer, idUsuario As Integer)
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            Dim bin = RepositorioBins.LeerBin(idBin, trx)
            If Not bin.Activo Then Throw New Exception("El bin está inactivo.")
            If bin.EstadoId = EstadoDespachado Then Throw New Exception("El bin figura como despachado (Salida de Packing).")
            If bin.UbicacionId = idUbicacion Then Throw New Exception("El bin ya está en esa ubicación.")

            ' La ubicación debe existir y estar activa.
            ' El espacio NO se bloquea aquí: la pantalla avisa antes si la cámara
            ' está llena y el operario decide (ver OcupacionUbicaciones.vb).
            Dim funcion As Integer
            Using cmd As New MySqlCommand(
                "SELECT funciones_id FROM tipos_ubicaciones WHERE id = @u AND estado = 1",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@u", idUbicacion)
                Dim r = cmd.ExecuteScalar()
                If r Is Nothing OrElse IsDBNull(r) Then Throw New Exception("La ubicación no existe o está inactiva.")
                funcion = Convert.ToInt32(r)
            End Using

            Dim nuevoEstado = EstadoParaUbicacion(funcion, bin.EstadoId)

            ' TODO: px/py/pz (posición dentro de la cámara) se dejan como están.
            ' Decide si al cambiar de cámara deben ponerse en NULL.
            Using cmd As New MySqlCommand(
                "UPDATE contenedores SET tipos_ubicaciones_id = @u, estados_contenedores_id = @e WHERE id = @id",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@u", idUbicacion)
                cmd.Parameters.AddWithValue("@e", nuevoEstado)
                cmd.Parameters.AddWithValue("@id", idBin)
                cmd.ExecuteNonQuery()
            End Using

            bin.UbicacionId = idUbicacion
            bin.EstadoId = nuevoEstado
            If funcion = FuncionSalida Then
                RepositorioBins.InsertarHistorial(bin, CInt(TipoMov.SalidaPacking), -bin.Neto, idUsuario, trx)
            Else
                RepositorioBins.InsertarHistorial(bin, CInt(TipoMov.TrasladoInterno), 0D, idUsuario, trx)
            End If

            trx.Commit()
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

End Class
