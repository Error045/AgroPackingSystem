Imports MySql.Data.MySqlClient

Public Class ucProcesoPaletizado

    Private _idProceso As Integer
    Private idDetalleValidado As Integer = 0
    Private procesoIdActual As Integer
    Private columnaBotonAgregada As Boolean = False

    Public Sub New(idProceso As Integer)
        InitializeComponent()
        _idProceso = idProceso
        procesoIdActual = idProceso
    End Sub

    ' --- CARGA INICIAL ---
    Private Sub ucProcesoPaletizado_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        CargarHistorialFull()
        btnProcesar.Enabled = False
        txtIdRecepcion.Focus()
    End Sub

    ' --- DISEÑO: PINTAR FILAS SEGÚN ESTADO ---
    Private Sub dgvHistorico_RowPrePaint(sender As Object, e As DataGridViewRowPrePaintEventArgs) Handles dgvHistorico.RowPrePaint
        If e.RowIndex >= 0 AndAlso Not dgvHistorico.Rows(e.RowIndex).IsNewRow Then
            Dim row As DataGridViewRow = dgvHistorico.Rows(e.RowIndex)

            ' Validamos de forma segura que la columna "Estado" exista en la grilla
            If dgvHistorico.Columns.Contains("Estado") Then
                If row.Cells("Estado").Value IsNot DBNull.Value AndAlso row.Cells("Estado").Value IsNot Nothing Then
                    Dim estadoActual As String = row.Cells("Estado").Value.ToString()

                    If estadoActual.StartsWith("Procesado", StringComparison.OrdinalIgnoreCase) Then
                        row.DefaultCellStyle.BackColor = Color.LightGreen
                        row.DefaultCellStyle.ForeColor = Color.Black
                    Else
                        row.DefaultCellStyle.BackColor = Color.White
                        row.DefaultCellStyle.ForeColor = Color.Black
                    End If
                End If
            End If
        End If
    End Sub

    ' --- CARGAR HISTORIAL DE BINES EN EL PALET ---
    Private Sub CargarHistorialFull()
        Try
            Dim sql As String = "SELECT a.id AS 'N° Contenedor', e.nombre AS Producto, f.nombre AS Variedad, g.nombre AS Calibre, " &
                                "a.kilos_brutos AS 'Kilos Brutos', a.kilos_netos AS 'Kilos Netos', a.fecha_registro AS Fecha, d.nombre AS Estado " &
                                "FROM contenedores a " &
                                "INNER JOIN procesos_bines_origen AS h ON a.id = h.contenedores_id " &
                                "INNER JOIN estados_contenedores d ON a.estados_contenedores_id = d.id " &
                                "INNER JOIN productos e ON a.productos_id = e.id " &
                                "INNER JOIN variedades f ON a.variedades_id = f.id " &
                                "INNER JOIN calibres g ON a.calibres_id = g.id " &
                                "INNER JOIN procesos_paletizado i ON h.procesos_paletizado_id = i.id " &
                                "Where i.estados_procesos_pallets_id = 1 " &    ' Cambiado filtro por estados_procesos_pallets_id, para filtrar sin necesidad de seleccionar un combobox ( importante siempre cerrar los procesos para evitar confución).
                                "Order By CASE WHEN d.nombre = 'Procesado' THEN 1 ELSE 2 END ASC, a.fecha_registro DESC;"

            Dim dt As New DataTable()

            Using cmd As New MySqlCommand(sql, ConexionBD.conexion)
                cmd.Parameters.AddWithValue("@procId", procesoIdActual)
                Dim da As New MySqlDataAdapter(cmd)

                ConexionBD.Abrir()
                da.Fill(dt)
            End Using

            dgvHistorico.DataSource = dt

        Catch ex As Exception
            MessageBox.Show("Error al cargar historial: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

    ' --- LÓGICA DE BÚSQUEDA Y VALIDACIÓN ---
    Private Sub btnBuscar_Click(sender As Object, e As EventArgs) Handles btnBuscar.Click
        ValidarCodigoBarras()
    End Sub

    Private Sub txtIdRecepcion_KeyDown(sender As Object, e As KeyEventArgs) Handles txtIdRecepcion.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            ValidarCodigoBarras()
        End If
    End Sub

    ' Regla única para validar y procesar (la misma que usa la app: ProcesoPallet.php en Laravel).
    ' Devuelve el motivo por el que el bin no se puede procesar, o "" si está listo.
    ' Requiere la conexión abierta.
    Private Function MotivoRechazo(idBin As Integer, Optional transaccion As MySqlTransaction = Nothing) As String
        Dim sql As String = "SELECT a.estados_contenedores_id, a.kilos_netos, IFNULL(d.nombre, '') AS estado_nombre, " &
                            "b.estados_bines_id, IFNULL(c.estados_procesos_pallets_id = 1 AND c.estado = 1, 0) AS en_curso " &
                            "FROM contenedores a " &
                            "LEFT JOIN estados_contenedores d ON a.estados_contenedores_id = d.id " &
                            "LEFT JOIN procesos_bines_origen b ON b.contenedores_id = a.id AND b.procesos_paletizado_id = @procesoid " &
                            "LEFT JOIN procesos_paletizado c ON b.procesos_paletizado_id = c.id " &
                            "WHERE a.id = @id ORDER BY b.id DESC LIMIT 1"

        Using cmd As New MySqlCommand(sql, ConexionBD.conexion, transaccion)
            cmd.Parameters.AddWithValue("@procesoid", procesoIdActual)
            cmd.Parameters.AddWithValue("@id", idBin)

            Using reader = cmd.ExecuteReader()
                If Not reader.Read() Then Return "El bin no existe"

                Dim estadoContenedor As Integer = Convert.ToInt32(reader("estados_contenedores_id"))
                Dim enOrden As Boolean = Not IsDBNull(reader("estados_bines_id"))

                ' 8 = Procesado para Pallet; en la orden, 4 = Procesado
                If estadoContenedor = 8 OrElse (enOrden AndAlso Convert.ToInt32(reader("estados_bines_id")) = 4) Then
                    Return "El bin ya fue procesado"
                End If
                If Not enOrden Then Return "No pertenece al proceso de paletizado"
                If Convert.ToInt32(reader("en_curso")) = 0 Then Return "El proceso ya no está en curso"

                ' 12 = Desecho, 17 = Salida de Packing, 18 = Vacío (traspasado), 20 = En Reproceso
                If {12, 17, 18, 20}.Contains(estadoContenedor) Then
                    Return "Estado del bin: " & reader("estado_nombre").ToString()
                End If
                If Convert.ToDecimal(reader("kilos_netos")) <= 0 Then Return "El bin no tiene kilos"
            End Using
        End Using

        Return ""
    End Function

    Private Sub MostrarRechazo(motivo As String)
        idDetalleValidado = 0
        lblEstado.Text = "❌ INVÁLIDO: " & motivo
        lblEstado.ForeColor = Color.Red
        btnProcesar.Enabled = False
        txtIdRecepcion.SelectAll()
        txtIdRecepcion.Focus()
    End Sub

    Private Sub ValidarCodigoBarras()
        Dim codigoLeido As String = txtIdRecepcion.Text.Trim()
        If String.IsNullOrEmpty(codigoLeido) Then Return

        ' Solo números: MySQL convertiría "123abc" en 123
        Dim idBin As Integer
        If Not Integer.TryParse(codigoLeido, idBin) Then
            MostrarRechazo("El código no corresponde a un bin")
            Return
        End If

        Try
            ConexionBD.Abrir()
            Dim motivo As String = MotivoRechazo(idBin)

            If motivo = "" Then
                idDetalleValidado = idBin
                lblEstado.Text = "✅ VÁLIDO: Registro encontrado en el proceso"
                lblEstado.ForeColor = Color.Green
                btnProcesar.Enabled = True
                btnProcesar.Focus()
            Else
                MostrarRechazo(motivo)
            End If
        Catch ex As Exception
            MessageBox.Show("Error al validar código: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

    ' --- PROCESAR EL CAMBIO (TRANSACCIONAL) ---
    Private Sub btnProcesar_Click(sender As Object, e As EventArgs) Handles btnProcesar.Click
        If idDetalleValidado = 0 Then Return

        Try
            ConexionBD.Abrir()

            Using transaccion = ConexionBD.conexion.BeginTransaction()
                Try
                    ' Bloquea el bin y vuelve a validar: pudo procesarse en la app o en otro equipo
                    Using cmdBloqueo As New MySqlCommand("SELECT id FROM contenedores WHERE id = @id FOR UPDATE", ConexionBD.conexion, transaccion)
                        cmdBloqueo.Parameters.AddWithValue("@id", idDetalleValidado)
                        cmdBloqueo.ExecuteScalar()
                    End Using

                    Dim motivo As String = MotivoRechazo(idDetalleValidado, transaccion)
                    If motivo <> "" Then
                        transaccion.Rollback()
                        MostrarRechazo(motivo)
                        Return
                    End If

                    ' 1. Actualizar el estado del contenedor a Procesado para Pallet (ID = 8)
                    Dim sqlProceso As String = "UPDATE contenedores SET estados_contenedores_id = 8 WHERE id = @id"

                    ' 2. Insertar el movimiento en el historial
                    Dim sqlDetalle As String = "INSERT INTO contenedores_historial (" &
                                               "tipos_movimientos_id, tipos_contenedores_id, contenedores_id, " &
                                               "tipos_ubicaciones_id, estados_contenedores_id, kilos_brutos, kilos_netos, " &
                                               "fecha_movimiento, users_id) " &
                                               "SELECT 4, tipos_contenedores_id, id, tipos_ubicaciones_id, 8, kilos_brutos, kilos_netos, NOW(), users_id_registro " &
                                               "FROM contenedores " &
                                               "WHERE id = @id;"

                    Using cmdProceso As New MySqlCommand(sqlProceso, ConexionBD.conexion, transaccion)
                        cmdProceso.Parameters.AddWithValue("@id", idDetalleValidado)
                        cmdProceso.ExecuteNonQuery()
                    End Using

                    Using cmdDetalle As New MySqlCommand(sqlDetalle, ConexionBD.conexion, transaccion)
                        cmdDetalle.Parameters.AddWithValue("@id", idDetalleValidado)
                        cmdDetalle.ExecuteNonQuery()
                    End Using

                    ' 3. Cerrar el bin en la orden (4 = Procesado), para que la app lo vea igual
                    Dim sqlOrden As String = "UPDATE procesos_bines_origen SET estados_bines_id = 4 " &
                                             "WHERE procesos_paletizado_id = @procesoid AND contenedores_id = @id"
                    Using cmdOrden As New MySqlCommand(sqlOrden, ConexionBD.conexion, transaccion)
                        cmdOrden.Parameters.AddWithValue("@procesoid", procesoIdActual)
                        cmdOrden.Parameters.AddWithValue("@id", idDetalleValidado)
                        cmdOrden.ExecuteNonQuery()
                    End Using

                    transaccion.Commit()

                    ' UI Limpieza inmediata para el siguiente escaneo
                    txtIdRecepcion.Clear()
                    lblEstado.Text = "Procesado con éxito"
                    lblEstado.ForeColor = Color.DarkGreen
                    btnProcesar.Enabled = False
                    idDetalleValidado = 0

                    CargarHistorialFull()
                    txtIdRecepcion.Focus()

                Catch ex As Exception
                    transaccion.Rollback()
                    Throw New Exception("Error interno en la transacción: " & ex.Message)
                End Try
            End Using

        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error de Procesamiento", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

End Class