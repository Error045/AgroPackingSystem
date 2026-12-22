Imports MySql.Data.MySqlClient
Imports System.Linq

' =====================================================================
' SERVICIO DE GUÍAS DE DESPACHO
' Cada método de escritura es UNA transacción. No muestra MessageBox.
' Ciclo de vida:  BORRADOR  ->  EMITIDA  ->  ANULADA
' Solo EMITIR toca el inventario (y congela kilos, precios y valores).
' =====================================================================
Public Class ServicioGuias

    Private Shared ReadOnly _reglas As IReglaGuia() = New IReglaGuia() {
        New ReglaBinDespachable(),
        New ReglaBinNoEnOtraGuia(),
        New ReglaTrazabilidadGuia(),
        New ReglaGrupoTipoSalida(),
        New ReglaGuiaHomogenea(),
        New ReglaDuenoDestinatario(),
        New ReglaBinSinPrecio()
    }

    ' =================================================================
    ' CONSULTAS PARA LA PANTALLA (sin transacción)
    ' =================================================================
    Private Shared Function Tabla(sql As String, ParamArray p() As MySqlParameter) As DataTable
        Dim dt As New DataTable()
        Try
            ConexionBD.Abrir()
            Using cmd As New MySqlCommand(sql, ConexionBD.conexion)
                If p IsNot Nothing AndAlso p.Length > 0 Then cmd.Parameters.AddRange(p)
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        Finally
            ConexionBD.Cerrar()
        End Try
        Return dt
    End Function

    Public Shared Function ListarTiposSalida() As DataTable
        Return Tabla("SELECT id, nombre FROM tipos_salidas WHERE estado = 1 ORDER BY nombre")
    End Function

    ' False si la guía es interna (ej. Repesaje) y emitirla no saca los bins del inventario
    Public Shared Function SacaInventario(guiaId As Integer) As Boolean
        Dim dt = Tabla("SELECT t.* FROM guias_despacho g JOIN tipos_salidas t ON t.id = g.tipos_salidas_id " &
                       "WHERE g.id = @id", New MySqlParameter("@id", guiaId))
        Return dt.Rows.Count = 0 OrElse LeerSacaInventario(dt.Rows(0))
    End Function

    ' Si la base aún no tiene la columna (script 2026-12-22), toda guía saca del inventario, como antes
    Private Shared Function LeerSacaInventario(tipo As DataRow) As Boolean
        If Not tipo.Table.Columns.Contains("saca_inventario") Then Return True
        Return Convert.ToInt32(tipo("saca_inventario")) = 1
    End Function

    Public Shared Function ListarPersonas() As DataTable
        Return Tabla("SELECT CAST(id AS SIGNED) AS id, " &
                     "CONCAT(nombre, IF(empresa IS NULL OR empresa = '', '', CONCAT(' - ', empresa))) AS nombre " &
                     "FROM personas WHERE estado = 1 ORDER BY nombre")
    End Function

    Public Shared Function ListarBorradores() As DataTable
        Return Tabla("SELECT g.id, CONCAT('Borrador #', g.id, ' · ', t.nombre, ' · ', " &
                     "DATE_FORMAT(g.fecha_guia, '%d-%m-%Y')) AS texto " &
                     "FROM guias_despacho g JOIN tipos_salidas t ON t.id = g.tipos_salidas_id " &
                     "WHERE g.estado = 'BORRADOR' ORDER BY g.id DESC")
    End Function

    ' Id del borrador en que está el bin (0 si no está en ningún borrador)
    Public Shared Function BorradorDeBin(binId As Integer) As Integer
        Dim dt = Tabla("SELECT g.id FROM guias_despacho_bins b JOIN guias_despacho g ON g.id = b.guias_despacho_id " &
                       "WHERE b.contenedores_id = @b AND g.estado = 'BORRADOR' LIMIT 1",
                       New MySqlParameter("@b", binId))
        Return If(dt.Rows.Count = 0, 0, Convert.ToInt32(dt.Rows(0)(0)))
    End Function

    ' Cantidad de bins y kilos netos actuales de un borrador
    Public Shared Function TotalesBorrador(guiaId As Integer, ByRef kilos As Decimal) As Integer
        Dim dt = Tabla("SELECT COUNT(*) AS n, COALESCE(SUM(c.kilos_netos), 0) AS kg " &
                       "FROM guias_despacho_bins b JOIN contenedores c ON c.id = b.contenedores_id " &
                       "WHERE b.guias_despacho_id = @g", New MySqlParameter("@g", guiaId))
        kilos = Convert.ToDecimal(dt.Rows(0)("kg"))
        Return Convert.ToInt32(dt.Rows(0)("n"))
    End Function

    ' Devuelve el id de la guía con ese número (0 si no existe)
    Public Shared Function BuscarGuiaPorNumero(numero As Integer) As Integer
        Dim dt = Tabla("SELECT id FROM guias_despacho WHERE numero = @n LIMIT 1",
                       New MySqlParameter("@n", numero))
        If dt.Rows.Count = 0 Then Return 0
        Return Convert.ToInt32(dt.Rows(0)("id"))
    End Function

    Public Shared Function CabeceraGuia(guiaId As Integer) As DataRow
        Dim dt = Tabla("SELECT g.*, t.nombre AS tipo_nombre FROM guias_despacho g " &
                       "JOIN tipos_salidas t ON t.id = g.tipos_salidas_id WHERE g.id = @id",
                       New MySqlParameter("@id", guiaId))
        If dt.Rows.Count = 0 Then Return Nothing
        Return dt.Rows(0)
    End Function

    ' Detalle para la grilla. En guías emitidas muestra la foto congelada.
    Public Shared Function DetalleGuia(guiaId As Integer) As DataTable
        Dim sql = "SELECT b.contenedores_id AS bin, p.nombre AS producto, v.nombre AS variedad, " &
                  "ca.nombre AS calibre, u.nombre AS ubicacion, " &
                  "COALESCE(b.kilos_brutos, c.kilos_brutos) AS bruto, " &
                  "COALESCE(b.tara, t.tara) AS tara, " &
                  "COALESCE(b.kilos_netos, c.kilos_netos) AS neto, " &
                  "pp.precio AS precio, " &
                  "(SELECT SUM(x.valor_cobro) FROM guias_despacho_recepciones x " &
                  "  WHERE x.guias_despacho_id = b.guias_despacho_id AND x.contenedores_id = b.contenedores_id) AS valor, " &
                  "(SELECT GROUP_CONCAT(cc.recepciones_id ORDER BY cc.recepciones_id SEPARATOR ',') " &
                  "  FROM contenedores_composicion cc WHERE cc.contenedores_id = c.id AND cc.kilos_netos > 0) AS recepciones " &
                  "FROM guias_despacho_bins b " &
                  "JOIN contenedores c ON c.id = b.contenedores_id " &
                  "JOIN productos p ON p.id = c.productos_id " &
                  "JOIN variedades v ON v.id = c.variedades_id " &
                  "JOIN calibres ca ON ca.id = c.calibres_id " &
                  "JOIN tipos_ubicaciones u ON u.id = c.tipos_ubicaciones_id " &
                  "JOIN tipos_contenedores t ON t.id = c.tipos_contenedores_id " &
                  "LEFT JOIN productos_precios pp ON pp.id = (SELECT MAX(z.id) FROM productos_precios z " &
                  "  WHERE z.contenedores_id = c.id AND z.estado = 1) " &
                  "WHERE b.guias_despacho_id = @g ORDER BY b.id"
        Return Tabla(sql, New MySqlParameter("@g", guiaId))
    End Function

    ' =================================================================
    ' CABECERA
    ' =================================================================
    Private Shared Function Nulo(texto As String) As Object
        If String.IsNullOrWhiteSpace(texto) Then Return DBNull.Value
        Return texto.Trim()
    End Function

    ' Crea (guiaId = 0) o actualiza el borrador. Devuelve el id de la guía.
    Public Shared Function GuardarCabecera(guiaId As Integer, tipoSalidaId As Integer, personaId As Integer,
                                           fechaGuia As Date, transportista As String, patente As String,
                                           chofer As String, observaciones As String,
                                           idUsuario As Integer) As Integer
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            If guiaId = 0 Then
                Dim sql = "INSERT INTO guias_despacho (tipos_salidas_id, personas_id, fecha_guia, transportista, " &
                          "patente, chofer, observaciones, estado, users_id) " &
                          "VALUES (@t, @p, @f, @tr, @pa, @ch, @ob, 'BORRADOR', @u)"
                Using cmd As New MySqlCommand(sql, ConexionBD.conexion, trx)
                    CargarParametrosCabecera(cmd, tipoSalidaId, personaId, fechaGuia, transportista, patente, chofer, observaciones)
                    cmd.Parameters.AddWithValue("@u", idUsuario)
                    cmd.ExecuteNonQuery()
                    guiaId = Convert.ToInt32(cmd.LastInsertedId)
                End Using
            Else
                Dim guia = LeerGuia(guiaId, trx)
                If guia.Estado <> "BORRADOR" Then Throw New Exception("Solo se puede modificar una guía en borrador.")
                Dim sql = "UPDATE guias_despacho SET tipos_salidas_id=@t, personas_id=@p, fecha_guia=@f, " &
                          "transportista=@tr, patente=@pa, chofer=@ch, observaciones=@ob WHERE id=@id"
                Using cmd As New MySqlCommand(sql, ConexionBD.conexion, trx)
                    CargarParametrosCabecera(cmd, tipoSalidaId, personaId, fechaGuia, transportista, patente, chofer, observaciones)
                    cmd.Parameters.AddWithValue("@id", guiaId)
                    cmd.ExecuteNonQuery()
                End Using
            End If

            trx.Commit()
            Return guiaId
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Function

    Private Shared Sub CargarParametrosCabecera(cmd As MySqlCommand, tipoSalidaId As Integer, personaId As Integer,
                                                fechaGuia As Date, transportista As String, patente As String,
                                                chofer As String, observaciones As String)
        cmd.Parameters.AddWithValue("@t", tipoSalidaId)
        cmd.Parameters.AddWithValue("@p", If(personaId > 0, CObj(personaId), CObj(DBNull.Value)))
        cmd.Parameters.AddWithValue("@f", fechaGuia.Date)
        cmd.Parameters.AddWithValue("@tr", Nulo(transportista))
        cmd.Parameters.AddWithValue("@pa", Nulo(patente))
        cmd.Parameters.AddWithValue("@ch", Nulo(chofer))
        cmd.Parameters.AddWithValue("@ob", Nulo(observaciones))
    End Sub

    ' =================================================================
    ' LECTURAS INTERNAS (dentro de transacción)
    ' =================================================================
    Private Shared Function LeerGuia(guiaId As Integer, trx As MySqlTransaction) As GuiaInfo
        Dim sql = "SELECT g.id, IFNULL(g.numero, 0) AS numero, g.estado, IFNULL(g.personas_id, 0) AS personas_id, " &
                  "g.facturada, t.id AS tipo_id, t.nombre, IFNULL(t.grupo_mezcla_requerido, 0) AS grupo, " &
                  "t.requiere_destinatario, t.cobra_servicio " &
                  "FROM guias_despacho g JOIN tipos_salidas t ON t.id = g.tipos_salidas_id " &
                  "WHERE g.id = @id FOR UPDATE"
        Dim guia As GuiaInfo
        Using cmd As New MySqlCommand(sql, ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@id", guiaId)
            Using rd = cmd.ExecuteReader()
                If Not rd.Read() Then Throw New Exception($"La guía {guiaId} no existe.")
                guia = New GuiaInfo With {
                    .Id = Convert.ToInt32(rd("id")),
                    .Numero = Convert.ToInt32(rd("numero")),
                    .Estado = rd("estado").ToString(),
                    .PersonaId = Convert.ToInt32(rd("personas_id")),
                    .Facturada = Convert.ToInt32(rd("facturada")) = 1,
                    .TipoSalida = New TipoSalidaInfo With {
                        .Id = Convert.ToInt32(rd("tipo_id")),
                        .Nombre = rd("nombre").ToString(),
                        .GrupoRequerido = Convert.ToInt32(rd("grupo")),
                        .RequiereDestinatario = Convert.ToInt32(rd("requiere_destinatario")) = 1,
                        .CobraServicio = Convert.ToInt32(rd("cobra_servicio")) = 1
                    }
                }
            End Using
        End Using

        Dim tipo As New DataTable()
        Using cmd As New MySqlCommand("SELECT * FROM tipos_salidas WHERE id = @t", ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@t", guia.TipoSalida.Id)
            Using da As New MySqlDataAdapter(cmd)
                da.Fill(tipo)
            End Using
        End Using
        guia.TipoSalida.SacaInventario = LeerSacaInventario(tipo.Rows(0))
        Return guia
    End Function

    Private Shared Function IdsBines(guiaId As Integer, trx As MySqlTransaction) As List(Of Integer)
        Dim ids As New List(Of Integer)
        Using cmd As New MySqlCommand(
            "SELECT contenedores_id FROM guias_despacho_bins WHERE guias_despacho_id = @g ORDER BY contenedores_id",
            ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@g", guiaId)
            Using rd = cmd.ExecuteReader()
                While rd.Read()
                    ids.Add(Convert.ToInt32(rd("contenedores_id")))
                End While
            End Using
        End Using
        Return ids
    End Function

    Private Shared Function CargarBines(ids As List(Of Integer), trx As MySqlTransaction) As List(Of BinInfo)
        Dim lista As New List(Of BinInfo)
        For Each id In ids.OrderBy(Function(i) i)
            lista.Add(RepositorioBins.LeerBin(id, trx))
        Next
        Return lista
    End Function

    ' Si el bin está en otra guía vigente devuelve su descripción, si no ""
    Private Shared Function BuscarOtraGuia(binId As Integer, guiaId As Integer, trx As MySqlTransaction) As String
        Using cmd As New MySqlCommand(
            "SELECT g.id, IFNULL(g.numero, 0) AS numero FROM guias_despacho_bins b " &
            "JOIN guias_despacho g ON g.id = b.guias_despacho_id " &
            "WHERE b.contenedores_id = @b AND b.vigente = 1 AND b.guias_despacho_id <> @g LIMIT 1",
            ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@b", binId)
            cmd.Parameters.AddWithValue("@g", guiaId)
            Using rd = cmd.ExecuteReader()
                If rd.Read() Then
                    Dim num = Convert.ToInt32(rd("numero"))
                    Return If(num > 0, $"N° {num}", $"borrador #{rd("id")}")
                End If
            End Using
        End Using
        Return ""
    End Function

    ' Precio vigente del bin (el último registro activo). Devuelve 0 si no hay.
    Private Shared Function ObtenerPrecio(binId As Integer, trx As MySqlTransaction, ByRef precioId As Integer) As Integer
        precioId = 0
        Using cmd As New MySqlCommand(
            "SELECT id, precio FROM productos_precios WHERE contenedores_id = @b AND estado = 1 " &
            "ORDER BY id DESC LIMIT 1", ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@b", binId)
            Using rd = cmd.ExecuteReader()
                If rd.Read() Then
                    precioId = Convert.ToInt32(rd("id"))
                    Return Convert.ToInt32(rd("precio"))
                End If
            End Using
        End Using
        Return 0
    End Function

    ' Ubicación "Salida" (la ubicación activa con funciones_id = FuncionSalida)
    Private Shared Function ObtenerUbicacionSalida(trx As MySqlTransaction) As Integer
        Using cmd As New MySqlCommand(
            "SELECT id FROM tipos_ubicaciones WHERE funciones_id = @f AND estado = 1 ORDER BY id LIMIT 1",
            ConexionBD.conexion, trx)
            cmd.Parameters.AddWithValue("@f", FuncionSalida)
            Dim r = cmd.ExecuteScalar()
            If r Is Nothing OrElse IsDBNull(r) Then
                Throw New Exception("No hay una ubicación 'Salida' activa (tipos_ubicaciones con funciones_id = " & FuncionSalida & ").")
            End If
            Return Convert.ToInt32(r)
        End Using
    End Function

    ' =================================================================
    ' REGLAS
    ' =================================================================
    Private Shared Function EvaluarBin(guia As GuiaInfo, bin As BinInfo, otros As List(Of BinInfo),
                                       trx As MySqlTransaction) As List(Of ResultadoRegla)
        Dim precioId As Integer = 0
        ObtenerPrecio(bin.Id, trx, precioId)
        Dim ctx As New ContextoGuia With {
            .Guia = guia, .Bin = bin, .OtrosBines = otros,
            .OtraGuia = BuscarOtraGuia(bin.Id, guia.Id, trx),
            .PrecioId = precioId
        }
        Dim lista As New List(Of ResultadoRegla)
        For Each regla In _reglas
            Dim res = regla.Evaluar(ctx)
            If res.Severidad <> Severidad.Ok Then lista.Add(res)
        Next
        Return lista
    End Function

    ' Evalúa la guía completa (todas sus reglas + condiciones de la cabecera)
    Private Shared Function EvaluarGuiaCompleta(guia As GuiaInfo, bines As List(Of BinInfo),
                                                trx As MySqlTransaction) As List(Of ResultadoRegla)
        Dim lista As New List(Of ResultadoRegla)
        If bines.Count = 0 Then lista.Add(ResultadoRegla.Bloquear("La guía no tiene bins."))
        If guia.TipoSalida.RequiereDestinatario AndAlso guia.PersonaId = 0 Then
            lista.Add(ResultadoRegla.Bloquear("Debe indicar el destinatario (cliente o dueño)."))
        End If
        For Each bin In bines
            Dim otros = bines.Where(Function(b) b.Id <> bin.Id).ToList()
            lista.AddRange(EvaluarBin(guia, bin, otros, trx))
        Next
        Return lista
    End Function

    ' =================================================================
    ' AGREGAR / QUITAR BINS (solo en borrador)
    ' Devuelve las ADVERTENCIAS; si hay un bloqueo lanza excepción.
    ' =================================================================
    Public Shared Function AgregarBin(guiaId As Integer, binId As Integer, idUsuario As Integer) As List(Of ResultadoRegla)
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            Dim guia = LeerGuia(guiaId, trx)
            If guia.Estado <> "BORRADOR" Then Throw New Exception("Solo se pueden agregar bins a una guía en borrador.")

            Dim ids = IdsBines(guiaId, trx)
            If ids.Contains(binId) Then Throw New Exception($"El bin {binId} ya está en esta guía.")

            Dim bin = RepositorioBins.LeerBin(binId, trx)
            Dim otros = CargarBines(ids, trx)

            Dim resultados = EvaluarBin(guia, bin, otros, trx)
            Dim bloqueos = resultados.Where(Function(r) r.Severidad = Severidad.Bloqueo).ToList()
            If bloqueos.Count > 0 Then Throw New Exception(String.Join(vbCrLf, bloqueos.Select(Function(b) b.Mensaje)))

            Using cmd As New MySqlCommand(
                "INSERT INTO guias_despacho_bins (guias_despacho_id, contenedores_id, vigente) VALUES (@g, @b, 1)",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@g", guiaId)
                cmd.Parameters.AddWithValue("@b", binId)
                cmd.ExecuteNonQuery()
            End Using

            trx.Commit()
            Return resultados.Where(Function(r) r.Severidad = Severidad.Advertencia).ToList()
        Catch ex As Exception
            trx?.Rollback()
            Dim mex = TryCast(ex, MySqlException)
            If mex IsNot Nothing AndAlso mex.Number = 1062 Then
                Throw New Exception($"El bin {binId} ya está en otra guía.")
            End If
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Function

    Public Shared Sub QuitarBin(guiaId As Integer, binId As Integer)
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()
            Dim guia = LeerGuia(guiaId, trx)
            If guia.Estado <> "BORRADOR" Then Throw New Exception("Solo se pueden quitar bins de una guía en borrador.")
            Using cmd As New MySqlCommand(
                "DELETE FROM guias_despacho_bins WHERE guias_despacho_id = @g AND contenedores_id = @b",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@g", guiaId)
                cmd.Parameters.AddWithValue("@b", binId)
                cmd.ExecuteNonQuery()
            End Using
            trx.Commit()
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

    ' =================================================================
    ' PREVISUALIZAR LA EMISIÓN (no guarda nada)
    ' =================================================================
    Public Shared Function PrevisualizarEmision(guiaId As Integer) As List(Of ResultadoRegla)
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()
            Dim guia = LeerGuia(guiaId, trx)
            If guia.Estado <> "BORRADOR" Then Throw New Exception("Solo se pueden emitir guías en borrador.")
            Dim bines = CargarBines(IdsBines(guiaId, trx), trx)
            Return EvaluarGuiaCompleta(guia, bines, trx)
        Finally
            trx?.Rollback()
            ConexionBD.Cerrar()
        End Try
    End Function

    ' =================================================================
    ' EMITIR: da de baja los bins y congela kilos, precios y valores.
    ' Devuelve el número de la guía.
    ' =================================================================
    Public Shared Function Emitir(guiaId As Integer, idUsuario As Integer,
                                  Optional advertenciasAceptadas As String = Nothing) As Integer
        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            Dim guia = LeerGuia(guiaId, trx)
            If guia.Estado <> "BORRADOR" Then Throw New Exception("Solo se pueden emitir guías en borrador.")

            Dim bines = CargarBines(IdsBines(guiaId, trx), trx)

            ' Revalidación con los datos reales de este instante
            Dim resultados = EvaluarGuiaCompleta(guia, bines, trx)
            Dim bloqueos = resultados.Where(Function(r) r.Severidad = Severidad.Bloqueo).ToList()
            If bloqueos.Count > 0 Then Throw New Exception(String.Join(vbCrLf, bloqueos.Select(Function(b) b.Mensaje)))

            ' Número correlativo
            Dim numero As Integer
            Using cmd As New MySqlCommand("SELECT IFNULL(MAX(numero), 0) + 1 FROM guias_despacho FOR UPDATE",
                                          ConexionBD.conexion, trx)
                numero = Convert.ToInt32(cmd.ExecuteScalar())
            End Using

            ' Ubicación "Salida" (funciones_id = 8): adonde van los bins despachados
            Dim ubicacionSalida As Integer = 0
            If guia.TipoSalida.SacaInventario Then ubicacionSalida = ObtenerUbicacionSalida(trx)

            For Each bin In bines
                Dim precioId As Integer = 0
                Dim precio = ObtenerPrecio(bin.Id, trx, precioId)

                ' Proceso del que salió el bin (puede ser NULL)
                Dim procesoId As Object = DBNull.Value
                Using cmd As New MySqlCommand("SELECT procesos_id FROM contenedores WHERE id = @id",
                                              ConexionBD.conexion, trx)
                    cmd.Parameters.AddWithValue("@id", bin.Id)
                    Dim r = cmd.ExecuteScalar()
                    If r IsNot Nothing AndAlso Not IsDBNull(r) Then procesoId = r
                End Using

                ' Foto del bin al salir
                Using cmd As New MySqlCommand(
                    "UPDATE guias_despacho_bins SET kilos_brutos=@b, tara=@t, kilos_netos=@n, estado_anterior_id=@ea, " &
                    "ubicacion_anterior_id=@ua " &
                    "WHERE guias_despacho_id=@g AND contenedores_id=@c", ConexionBD.conexion, trx)
                    cmd.Parameters.AddWithValue("@b", bin.Bruto)
                    cmd.Parameters.AddWithValue("@t", bin.Tara)
                    cmd.Parameters.AddWithValue("@n", bin.Neto)
                    cmd.Parameters.AddWithValue("@ea", bin.EstadoId)      ' estado antes de salir (para poder anular)
                    cmd.Parameters.AddWithValue("@ua", bin.UbicacionId)   ' cámara donde estaba (para poder anular)
                    cmd.Parameters.AddWithValue("@g", guiaId)
                    cmd.Parameters.AddWithValue("@c", bin.Id)
                    cmd.ExecuteNonQuery()
                End Using

                ' Guía interna (ej. Repesaje): solo queda la foto de los kilos. El bin sigue
                ' en su cámara y se libera para poder ir después en una guía de venta o despacho.
                If Not guia.TipoSalida.SacaInventario Then
                    Using cmd As New MySqlCommand(
                        "UPDATE guias_despacho_bins SET vigente = NULL WHERE guias_despacho_id=@g AND contenedores_id=@c",
                        ConexionBD.conexion, trx)
                        cmd.Parameters.AddWithValue("@g", guiaId)
                        cmd.Parameters.AddWithValue("@c", bin.Id)
                        cmd.ExecuteNonQuery()
                    End Using
                    Continue For
                End If

                ' Un renglón por recepción (base del cobro)
                Dim sumaComp = bin.Composicion.Sum(Function(c) c.Kilos)
                For Each item In bin.Composicion
                    Dim valor As Decimal = 0D
                    If precio > 0 Then
                        If PrecioPorKilo Then
                            valor = Math.Round(precio * item.Kilos, 0)
                        ElseIf sumaComp > 0 Then
                            valor = Math.Round(precio * (item.Kilos / sumaComp), 0)   ' precio por bin, repartido
                        End If
                    End If
                    Using cmd As New MySqlCommand(
                        "INSERT INTO guias_despacho_recepciones (guias_despacho_id, contenedores_id, recepciones_id, " &
                        "procesos_id, kilos_netos, productos_precios_id, precio_aplicado, valor_cobro) " &
                        "VALUES (@g, @c, @r, @p, @k, @pp, @pa, @v)", ConexionBD.conexion, trx)
                        cmd.Parameters.AddWithValue("@g", guiaId)
                        cmd.Parameters.AddWithValue("@c", bin.Id)
                        cmd.Parameters.AddWithValue("@r", item.RecepcionId)
                        cmd.Parameters.AddWithValue("@p", procesoId)
                        cmd.Parameters.AddWithValue("@k", item.Kilos)
                        cmd.Parameters.AddWithValue("@pp", If(precioId > 0, CObj(precioId), CObj(DBNull.Value)))
                        cmd.Parameters.AddWithValue("@pa", If(precio > 0, CObj(precio), CObj(DBNull.Value)))
                        cmd.Parameters.AddWithValue("@v", If(precio > 0, CObj(valor), CObj(DBNull.Value)))
                        cmd.ExecuteNonQuery()
                    End Using
                Next

                ' Baja del inventario: pasa a la ubicación Salida con estado 17
                ' (los kilos del bin se conservan como histórico)
                Using cmd As New MySqlCommand(
                    "UPDATE contenedores SET estados_contenedores_id = @e, tipos_ubicaciones_id = @u, estado = 0 WHERE id = @id",
                    ConexionBD.conexion, trx)
                    cmd.Parameters.AddWithValue("@e", EstadoDespachado)
                    cmd.Parameters.AddWithValue("@u", ubicacionSalida)
                    cmd.Parameters.AddWithValue("@id", bin.Id)
                    cmd.ExecuteNonQuery()
                End Using
                bin.EstadoId = EstadoDespachado
                bin.UbicacionId = ubicacionSalida
                RepositorioBins.InsertarHistorial(bin, CInt(TipoMov.SalidaPacking), -bin.Neto, idUsuario, trx)
            Next

            Using cmd As New MySqlCommand(
                "UPDATE guias_despacho SET numero=@n, estado='EMITIDA', fecha_emision=NOW(), advertencias=@adv " &
                "WHERE id=@id", ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@n", numero)
                cmd.Parameters.AddWithValue("@adv", Nulo(advertenciasAceptadas))
                cmd.Parameters.AddWithValue("@id", guiaId)
                cmd.ExecuteNonQuery()
            End Using

            trx.Commit()
            Return numero
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Function

    ' =================================================================
    ' ANULAR (borrador o emitida). Si estaba emitida, devuelve los bins al inventario.
    ' =================================================================
    Public Shared Sub Anular(guiaId As Integer, idUsuario As Integer, motivo As String)
        If String.IsNullOrWhiteSpace(motivo) Then Throw New Exception("Debe indicar el motivo de la anulación.")

        Dim trx As MySqlTransaction = Nothing
        Try
            ConexionBD.Abrir()
            trx = ConexionBD.conexion.BeginTransaction()

            Dim guia = LeerGuia(guiaId, trx)
            If guia.Estado = "ANULADA" Then Throw New Exception("La guía ya está anulada.")
            If guia.Facturada Then Throw New Exception("La guía ya fue facturada y no se puede anular.")

            If guia.Estado = "EMITIDA" AndAlso guia.TipoSalida.SacaInventario Then
                For Each bin In CargarBines(IdsBines(guiaId, trx), trx)
                    If bin.EstadoId <> EstadoDespachado Then
                        Throw New Exception($"El bin {bin.Id} ya no figura como despachado.")
                    End If
                    ' Se restituyen el estado y la ubicación que tenía antes de salir
                    ' (frío, maduración, etc.). Si la guía es antigua y no los guardó:
                    ' estado = EstadoConFruta y la ubicación se deja como está.
                    Dim estadoRestituir As Integer = EstadoConFruta
                    Dim ubicacionRestituir As Integer = bin.UbicacionId
                    Using cmd As New MySqlCommand(
                        "SELECT estado_anterior_id, ubicacion_anterior_id FROM guias_despacho_bins " &
                        "WHERE guias_despacho_id = @g AND contenedores_id = @c", ConexionBD.conexion, trx)
                        cmd.Parameters.AddWithValue("@g", guiaId)
                        cmd.Parameters.AddWithValue("@c", bin.Id)
                        Using rd = cmd.ExecuteReader()
                            If rd.Read() Then
                                If Not IsDBNull(rd("estado_anterior_id")) Then estadoRestituir = Convert.ToInt32(rd("estado_anterior_id"))
                                If Not IsDBNull(rd("ubicacion_anterior_id")) Then ubicacionRestituir = Convert.ToInt32(rd("ubicacion_anterior_id"))
                            End If
                        End Using
                    End Using
                    Using cmd As New MySqlCommand(
                        "UPDATE contenedores SET estado = 1, estados_contenedores_id = @e, tipos_ubicaciones_id = @u WHERE id = @id",
                        ConexionBD.conexion, trx)
                        cmd.Parameters.AddWithValue("@e", estadoRestituir)
                        cmd.Parameters.AddWithValue("@u", ubicacionRestituir)
                        cmd.Parameters.AddWithValue("@id", bin.Id)
                        cmd.ExecuteNonQuery()
                    End Using
                    bin.EstadoId = estadoRestituir
                    bin.UbicacionId = ubicacionRestituir
                    RepositorioBins.InsertarHistorial(bin, CInt(TipoMov.ReingresoAnulacion), bin.Neto, idUsuario, trx)
                Next
            End If

            Using cmd As New MySqlCommand(
                "UPDATE guias_despacho_bins SET vigente = NULL WHERE guias_despacho_id = @g",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@g", guiaId)
                cmd.ExecuteNonQuery()
            End Using
            Using cmd As New MySqlCommand(
                "UPDATE guias_despacho SET estado='ANULADA', motivo_anulacion=@m, fecha_anulacion=NOW() WHERE id=@id",
                ConexionBD.conexion, trx)
                cmd.Parameters.AddWithValue("@m", motivo.Trim())
                cmd.Parameters.AddWithValue("@id", guiaId)
                cmd.ExecuteNonQuery()
            End Using

            trx.Commit()
        Catch
            trx?.Rollback()
            Throw
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

End Class
