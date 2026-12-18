Imports MySql.Data.MySqlClient

Public Class ucReprocesoEstado

    Private _idReprocesoSeleccionado As Integer = 0

    Private Sub ucReprocesoEstado_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Iconos de Botones (Segoe MDL2 Assets)
        btnVer.Font = New Font("Segoe MDL2 Assets", 14)
        btnVer.Text = ChrW(&HE7B3)
        btnVer.ForeColor = Color.Olive
        btnVer.BackColor = Color.PaleGreen

        ucEditar.Font = New Font("Segoe MDL2 Assets", 14)
        ucEditar.Text = ChrW(&HE104)
        ucEditar.ForeColor = Color.CadetBlue

        btnEliminar.Font = New Font("Segoe MDL2 Assets", 14)
        btnEliminar.Text = ChrW(&HE107)
        btnEliminar.ForeColor = Color.Red

        CargarComboReprocesos()
    End Sub

    Private Sub CargarComboReprocesos()
        Dim sql As String = "SELECT id, CONCAT('Reproceso N° ', id, ' (Creado: ', DATE_FORMAT(fecha, '%d-%m-%Y'), ')') AS nombre " &
                            "FROM reprocesos " &
                            "WHERE estados_reprocesos_id = 1 " &
                            "ORDER BY id DESC"

        Dim dtReprocesos As DataTable = ObtenerDatos(sql)

        RemoveHandler cmbProcesoEstado.SelectedIndexChanged, AddressOf cmbProcesoEstado_SelectedIndexChanged

        cmbProcesoEstado.DataSource = dtReprocesos
        cmbProcesoEstado.DisplayMember = "nombre"
        cmbProcesoEstado.ValueMember = "id"
        cmbProcesoEstado.SelectedIndex = -1

        lblIdProceso.Text = ""
        _idReprocesoSeleccionado = 0

        AddHandler cmbProcesoEstado.SelectedIndexChanged, AddressOf cmbProcesoEstado_SelectedIndexChanged
    End Sub

    Private Sub cmbProcesoEstado_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbProcesoEstado.SelectedIndexChanged
        If cmbProcesoEstado.SelectedIndex <> -1 AndAlso cmbProcesoEstado.SelectedValue IsNot Nothing Then
            Dim idTmp As String = cmbProcesoEstado.SelectedValue.ToString()
            lblIdProceso.Text = idTmp
            Integer.TryParse(idTmp, _idReprocesoSeleccionado)
        Else
            lblIdProceso.Text = ""
            _idReprocesoSeleccionado = 0
        End If
    End Sub

    Private Sub btnTerminarProceso_Click(sender As Object, e As EventArgs) Handles btnTerminarProceso.Click
        If String.IsNullOrEmpty(lblIdProceso.Text) OrElse _idReprocesoSeleccionado = 0 Then
            MessageBox.Show("Debe seleccionar un reproceso de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        ' VALIDACIÓN: Verificar si hay bines pendientes en el reproceso (estado EstadoEnReproceso)
        Dim sqlValidacion As String = "SELECT COUNT(*) FROM reprocesos_bines_origen rbo " &
                                      "INNER JOIN contenedores c ON rbo.contenedores_id = c.id " &
                                      "WHERE rbo.reprocesos_id = @id AND c.estados_contenedores_id = @estRepro"

        Dim conteoPendientes As Integer = 0
        Try
            ConexionBD.Abrir()
            Using cmdCheck As New MySqlCommand(sqlValidacion, ConexionBD.conexion)
                cmdCheck.Parameters.AddWithValue("@id", _idReprocesoSeleccionado)
                cmdCheck.Parameters.AddWithValue("@estRepro", EstadoEnReproceso)
                conteoPendientes = Convert.ToInt32(cmdCheck.ExecuteScalar())
            End Using
            ConexionBD.Cerrar()

            If conteoPendientes > 0 Then
                MessageBox.Show("No se puede cerrar el reproceso porque tiene contenedores pendientes de procesar.", "Acceso Denegado", MessageBoxButtons.OK, MessageBoxIcon.Stop)
                Return
            End If
        Catch ex As Exception
            If ConexionBD.conexion.State = ConnectionState.Open Then ConexionBD.Cerrar()
            MessageBox.Show("Error al validar bines: " & ex.Message)
            Return
        End Try

        ' EJECUCIÓN DEL CIERRE
        If MessageBox.Show($"¿Desea cerrar el Reproceso N° {lblIdProceso.Text}?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Try
                ConexionBD.Abrir()
                Using transaccion = ConexionBD.conexion.BeginTransaction()
                    Try
                        Dim sqlUpdate As String = "UPDATE reprocesos SET estados_reprocesos_id = 2, updated_at = NOW() WHERE id = @id"
                        Using cmd = New MySqlCommand(sqlUpdate, ConexionBD.conexion, transaccion)
                            cmd.Parameters.AddWithValue("@id", _idReprocesoSeleccionado)
                            cmd.ExecuteNonQuery()
                        End Using

                        transaccion.Commit()
                        MessageBox.Show("Reproceso finalizado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        CargarComboReprocesos()

                    Catch ex As Exception
                        transaccion.Rollback()
                        Throw New Exception(ex.Message)
                    End Try
                End Using
            Catch ex As Exception
                MessageBox.Show("No se pudo finalizar: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                ConexionBD.Cerrar()
            End Try
        End If
    End Sub

    Private Sub btnVer_Click(sender As Object, e As EventArgs) Handles btnVer.Click, btnSiguiente.Click
        If _idReprocesoSeleccionado > 0 Then
            Dim frm = TryCast(Application.OpenForms("Form1"), Form1)
            If frm IsNot Nothing Then
                ' Instancia el control de calibrado/registro específico para reprocesos pasando el ID
                Dim ucCalibRepro As New ucReprocesoCalibrado(_idReprocesoSeleccionado)
                ucCalibRepro.Dock = DockStyle.Fill

                frm.pnlContenedor.Controls.Clear()
                frm.pnlContenedor.Controls.Add(ucCalibRepro)
                ucCalibRepro.BringToFront()
            End If
        Else
            MsgBox("Por favor, seleccione un Reproceso de la lista.")
        End If
    End Sub

    Private Sub btnEliminar_Click(sender As Object, e As EventArgs) Handles btnEliminar.Click
        If _idReprocesoSeleccionado = 0 Then
            MessageBox.Show("Seleccione un reproceso.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        If MessageBox.Show($"¿Desea ELIMINAR por completo el Reproceso N° {_idReprocesoSeleccionado}?", "Peligro", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes Then
            Try
                ConexionBD.Abrir()
                Using transaccion = ConexionBD.conexion.BeginTransaction()
                    Try
                        ' Eliminar detalles de la tabla intermedia
                        Dim sqlDelDetalle As String = "DELETE FROM reprocesos_bines_origen WHERE reprocesos_id = @id"
                        Using cmdDet = New MySqlCommand(sqlDelDetalle, ConexionBD.conexion, transaccion)
                            cmdDet.Parameters.AddWithValue("@id", _idReprocesoSeleccionado)
                            cmdDet.ExecuteNonQuery()
                        End Using

                        ' Eliminar la cabecera del reproceso
                        Dim sqlDelCabecera As String = "DELETE FROM reprocesos WHERE id = @id"
                        Using cmdCab = New MySqlCommand(sqlDelCabecera, ConexionBD.conexion, transaccion)
                            cmdCab.Parameters.AddWithValue("@id", _idReprocesoSeleccionado)
                            cmdCab.ExecuteNonQuery()
                        End Using

                        transaccion.Commit()
                        MessageBox.Show("Reproceso eliminado correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information)
                        CargarComboReprocesos()

                    Catch ex As Exception
                        transaccion.Rollback()
                        Throw New Exception(ex.Message)
                    End Try
                End Using
            Catch ex As Exception
                MessageBox.Show("Error al eliminar: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                ConexionBD.Cerrar()
            End Try
        End If
    End Sub

    Private Sub cmbProcesoEstado_DrawItem(sender As Object, e As DrawItemEventArgs) Handles cmbProcesoEstado.DrawItem
        e.DrawBackground()
        If e.Index >= 0 Then
            Dim texto As String = cmbProcesoEstado.GetItemText(cmbProcesoEstado.Items(e.Index))
            Dim formato As New StringFormat() With {.LineAlignment = StringAlignment.Center, .Alignment = StringAlignment.Near}
            Using brush As New SolidBrush(e.ForeColor)
                e.Graphics.DrawString(texto, e.Font, brush, e.Bounds, formato)
            End Using
        End If
        e.DrawFocusRectangle()
    End Sub

End Class