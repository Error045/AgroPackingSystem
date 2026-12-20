Imports System.Globalization
Imports MySql.Data.MySqlClient

Public Class ucReproceso

    Private Const ESTADO_PROCESO_ACTIVO As Integer = 2
    Private Const ESTADO_CONTENEDOR_REPROCESO As Integer = EstadoEnReproceso
    Private Const UBICACION_REPROCESO As Integer = 2
    Private Const ESTADO_BIN_INICIAL As Integer = 1
    Private Const ESTADO_DETALLE_ACTIVO As Integer = 1
    Private Const TIPO_MOVIMIENTO_REPROCESO As Integer = 2

    Private dtOrigen As New DataTable()
    Private dtReprocesar As New DataTable()
    Private cargandoCombos As Boolean = False

    Private Sub ucReproceso_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ConfigurarTablas()
        CargarComboProcesos()
    End Sub

    Private Sub ConfigurarTablas()
        Dim columnasTexto As String() = {"id", "recepciones_id", "persona", "tipo", "producto", "variedad", "calibre"}
        For Each col In columnasTexto
            dtOrigen.Columns.Add(col, GetType(String))
            dtReprocesar.Columns.Add(col, GetType(String))
        Next

        For Each colKilos In {"kilos_brutos", "kilos_netos"}
            dtOrigen.Columns.Add(colKilos, GetType(Decimal))
            dtReprocesar.Columns.Add(colKilos, GetType(Decimal))
        Next

        dgvOrigen.DataSource = dtOrigen
        dgvReprocesar.DataSource = dtReprocesar

        ConfigurarGrid(dgvOrigen)
        ConfigurarGrid(dgvReprocesar)
    End Sub

    Private Sub ConfigurarGrid(grid As DataGridView)
        grid.AllowUserToAddRows = False
        grid.AllowUserToDeleteRows = False
        grid.ReadOnly = True
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect

        If grid.Columns("recepciones_id") IsNot Nothing Then grid.Columns("recepciones_id").Visible = False
        If grid.Columns("kilos_brutos") IsNot Nothing Then grid.Columns("kilos_brutos").Visible = False
    End Sub

    Private Sub CargarComboProcesos()
        Dim dtProcesos As New DataTable()
        cargandoCombos = True

        Try
            ConexionBD.Abrir()
            Dim query As String =
                "SELECT a.id, CONCAT(a.id, ' - ', tr.tipo, ': ', c.nombre, ' (', DATE_FORMAT(a.created_at, '%d-%m-%Y'), ')') AS nombre " &
                "FROM procesos a " &
                "INNER JOIN recepciones b ON a.recepciones_id = b.id " &
                "INNER JOIN personas c ON b.personas_id = c.id " &
                "INNER JOIN tipos_recepciones tr ON b.tipos_recepciones_id = tr.id " &
                "WHERE a.estados_procesos_id = @estadoProceso " &
                "ORDER BY a.recepciones_id DESC;"

            Using cmd As New MySqlCommand(query, ConexionBD.conexion)
                cmd.Parameters.Add("@estadoProceso", MySqlDbType.Int32).Value = ESTADO_PROCESO_ACTIVO
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dtProcesos)
                End Using
            End Using

            cmbProceso.DisplayMember = "nombre"
            cmbProceso.ValueMember = "id"
            cmbProceso.DataSource = dtProcesos
            cmbProceso.SelectedIndex = -1
        Catch ex As Exception
            MessageBox.Show("Error al cargar procesos: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            cargandoCombos = False
            ConexionBD.Cerrar()
        End Try
    End Sub

    Private Sub cmbProceso_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbProceso.SelectedIndexChanged
        If cargandoCombos OrElse cmbProceso.SelectedValue Is Nothing OrElse TypeOf cmbProceso.SelectedValue Is DataRowView Then
            Return
        End If

        Dim idProceso As Integer
        If Integer.TryParse(cmbProceso.SelectedValue.ToString(), idProceso) Then
            CargarBinesOrigen(idProceso)
        End If
    End Sub

    Private Sub CargarBinesOrigen(idProceso As Integer)
        dtOrigen.Clear()
        dtReprocesar.Clear()

        Try
            ConexionBD.Abrir()
            Dim query As String =
                "SELECT DISTINCT a.id, a.recepciones_id, g.nombre AS persona, tr.tipo AS tipo, " &
                "e.nombre AS producto, f.nombre AS variedad, d.nombre AS calibre, " &
                "a.kilos_brutos, a.kilos_netos " &
                "FROM contenedores a " &
                "INNER JOIN recepciones b ON a.recepciones_id = b.id " &
                "INNER JOIN tipos_recepciones tr ON b.tipos_recepciones_id = tr.id " &
                "INNER JOIN procesos_recepciones pr ON b.id = pr.recepciones_id " &
                "INNER JOIN procesos c ON pr.procesos_id = c.id " &
                "INNER JOIN calibres d ON a.calibres_id = d.id " &
                "INNER JOIN productos e ON a.productos_id = e.id " &
                "INNER JOIN variedades f ON a.variedades_id = f.id " &
                "INNER JOIN personas g ON b.personas_id = g.id " &
                "WHERE c.id = @idProceso " &
                "AND c.estados_procesos_id = @estadoProceso " &
                "AND d.estados_calibres_id = 1 " &
                "AND a.estados_contenedores_id <> @estadoReproceso;"

            Using cmd As New MySqlCommand(query, ConexionBD.conexion)
                cmd.Parameters.Add("@idProceso", MySqlDbType.Int32).Value = idProceso
                cmd.Parameters.Add("@estadoProceso", MySqlDbType.Int32).Value = ESTADO_PROCESO_ACTIVO
                cmd.Parameters.Add("@estadoReproceso", MySqlDbType.Int32).Value = ESTADO_CONTENEDOR_REPROCESO
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dtOrigen)
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error al cargar los contenedores: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            ConexionBD.Cerrar()
        End Try
    End Sub

    Private Sub btnAgregar_Click(sender As Object, e As EventArgs) Handles btnAgregar.Click
        MoverFilas(dgvOrigen, dtOrigen, dtReprocesar)
    End Sub

    Private Sub btnQuitar_Click(sender As Object, e As EventArgs) Handles btnQuitar.Click
        MoverFilas(dgvReprocesar, dtReprocesar, dtOrigen)
    End Sub

    Private Sub MoverFilas(gridOrigen As DataGridView, tablaOrigen As DataTable, tablaDestino As DataTable)
        If gridOrigen.SelectedRows.Count = 0 Then Return

        Dim filasAMover As New List(Of DataRow)()
        For Each row As DataGridViewRow In gridOrigen.SelectedRows
            Dim drv = TryCast(row.DataBoundItem, DataRowView)
            If drv IsNot Nothing Then
                filasAMover.Add(drv.Row)
            End If
        Next

        For Each fila In filasAMover
            If fila.RowState = DataRowState.Deleted OrElse fila.RowState = DataRowState.Detached Then Continue For

            Dim idActual = fila("id")?.ToString()
            Dim yaExiste = tablaDestino.AsEnumerable().Any(Function(r) r.RowState <> DataRowState.Deleted AndAlso r("id")?.ToString() = idActual)

            If Not yaExiste Then
                tablaDestino.ImportRow(fila)
            End If
            tablaOrigen.Rows.Remove(fila)
        Next

        tablaOrigen.AcceptChanges()
        tablaDestino.AcceptChanges()
    End Sub

    Private Sub btnCrearReProceso_Click(sender As Object, e As EventArgs) Handles btnCrearReProceso.Click
        If dtReprocesar.Rows.Count = 0 Then
            MessageBox.Show("No hay contenedores seleccionados para reprocesar.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim binesProcesados As Integer = 0
        Dim procesoExitoso As Boolean = False
        Dim idReprocesoGenerado As Long = 0

        Try
            ConexionBD.Abrir()

            Using transaction As MySqlTransaction = ConexionBD.conexion.BeginTransaction()
                Try
                    Dim sqlCabecera As String = "INSERT INTO reprocesos (fecha) VALUES (NOW());"
                    Using cmdCabecera As New MySqlCommand(sqlCabecera, ConexionBD.conexion, transaction)
                        cmdCabecera.ExecuteNonQuery()
                        idReprocesoGenerado = cmdCabecera.LastInsertedId
                    End Using

                    Dim sqlDetalle As String =
                        "INSERT INTO reprocesos_bines_origen (reprocesos_id, recepciones_id, contenedores_id, estados_bines_id, fecha, estado) " &
                        "VALUES (@reprocesos_id, @recepciones_id, @contenedores_id, @estadoBin, NOW(), @estadoDetalle);"

                    Dim sqlUpdateContenedor As String =
                        "UPDATE contenedores SET estados_contenedores_id = @estadoCont, tipos_ubicaciones_id = @ubicacion " &
                        "WHERE id = @contenedores_id;"

                    Dim sqlHistorial As String =
                        "INSERT INTO contenedores_historial (contenedores_id, tipos_movimientos_id, tipos_ubicaciones_id, estados_contenedores_id, kilos_brutos, kilos_netos) " &
                        "VALUES (@contenedores_id, @tipoMov, @ubicacion, @estadoCont, @kilos_brutos, @kilos_netos);"

                    Using cmdDetalle As New MySqlCommand(sqlDetalle, ConexionBD.conexion, transaction),
                          cmdUpdate As New MySqlCommand(sqlUpdateContenedor, ConexionBD.conexion, transaction),
                          cmdHistorial As New MySqlCommand(sqlHistorial, ConexionBD.conexion, transaction)

                        Dim pRepId = cmdDetalle.Parameters.Add("@reprocesos_id", MySqlDbType.Int64)
                        Dim pRecId = cmdDetalle.Parameters.Add("@recepciones_id", MySqlDbType.Int32)
                        Dim pContDetId = cmdDetalle.Parameters.Add("@contenedores_id", MySqlDbType.Int32)
                        cmdDetalle.Parameters.Add("@estadoBin", MySqlDbType.Int32).Value = ESTADO_BIN_INICIAL
                        cmdDetalle.Parameters.Add("@estadoDetalle", MySqlDbType.Int32).Value = ESTADO_DETALLE_ACTIVO

                        Dim pEstContUpd = cmdUpdate.Parameters.Add("@estadoCont", MySqlDbType.Int32)
                        Dim pUbicUpd = cmdUpdate.Parameters.Add("@ubicacion", MySqlDbType.Int32)
                        Dim pContUpdId = cmdUpdate.Parameters.Add("@contenedores_id", MySqlDbType.Int32)
                        pEstContUpd.Value = ESTADO_CONTENEDOR_REPROCESO
                        pUbicUpd.Value = UBICACION_REPROCESO

                        Dim pContHistId = cmdHistorial.Parameters.Add("@contenedores_id", MySqlDbType.Int32)
                        cmdHistorial.Parameters.Add("@tipoMov", MySqlDbType.Int32).Value = TIPO_MOVIMIENTO_REPROCESO
                        cmdHistorial.Parameters.Add("@ubicacion", MySqlDbType.Int32).Value = UBICACION_REPROCESO
                        cmdHistorial.Parameters.Add("@estadoCont", MySqlDbType.Int32).Value = ESTADO_CONTENEDOR_REPROCESO
                        Dim pKilosBrutos = cmdHistorial.Parameters.Add("@kilos_brutos", MySqlDbType.Decimal)
                        Dim pKilosNetos = cmdHistorial.Parameters.Add("@kilos_netos", MySqlDbType.Decimal)

                        For Each row As DataRow In dtReprocesar.Rows
                            If row.RowState = DataRowState.Deleted OrElse row.RowState = DataRowState.Detached Then Continue For

                            Dim contenedorId As Integer = Convert.ToInt32(row("id"), CultureInfo.InvariantCulture)
                            Dim recepcionId As Integer = Convert.ToInt32(row("recepciones_id"), CultureInfo.InvariantCulture)
                            Dim kilosBrutos As Decimal = LeerDecimal(row, "kilos_brutos")
                            Dim kilosNetos As Decimal = LeerDecimal(row, "kilos_netos")

                            pRepId.Value = idReprocesoGenerado
                            pRecId.Value = recepcionId
                            pContDetId.Value = contenedorId
                            cmdDetalle.ExecuteNonQuery()

                            pContUpdId.Value = contenedorId
                            cmdUpdate.ExecuteNonQuery()

                            pContHistId.Value = contenedorId
                            pKilosBrutos.Value = kilosBrutos
                            pKilosNetos.Value = kilosNetos
                            cmdHistorial.ExecuteNonQuery()

                            binesProcesados += 1
                        Next
                    End Using

                    transaction.Commit()
                    procesoExitoso = True
                Catch exSql As Exception
                    transaction.Rollback()
                    Throw New Exception("Error durante la transacción de bines. No se guardó ningún cambio. Detalle: " & exSql.Message)
                End Try
            End Using

        Catch ex As Exception
            MessageBox.Show("Error al guardar el reproceso: " & ex.Message, "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            ConexionBD.Cerrar()
        End Try

        If procesoExitoso Then
            MessageBox.Show("Se han pasado a reproceso " & binesProcesados & " bines correctamente." & vbCrLf &
                            "ID de Reproceso Generado: " & idReprocesoGenerado, "Proceso Exitoso", MessageBoxButtons.OK, MessageBoxIcon.Information)

            dtReprocesar.Clear()
            If cmbProceso.SelectedValue IsNot Nothing AndAlso TypeOf cmbProceso.SelectedValue IsNot DataRowView Then
                Dim idProceso As Integer
                If Integer.TryParse(cmbProceso.SelectedValue.ToString(), idProceso) Then
                    CargarBinesOrigen(idProceso)
                End If
            End If
        End If
    End Sub

    Private Function LeerDecimal(row As DataRow, nombreColumna As String) As Decimal
        If row Is Nothing OrElse Not row.Table.Columns.Contains(nombreColumna) OrElse row.IsNull(nombreColumna) Then
            Return 0D
        End If
        Return Convert.ToDecimal(row(nombreColumna), CultureInfo.InvariantCulture)
    End Function

End Class