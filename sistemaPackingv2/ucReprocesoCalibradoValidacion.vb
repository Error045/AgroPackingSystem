Imports MySql.Data.MySqlClient

Public Class ucReprocesoCalibradoValidacion
    Inherits System.Windows.Forms.UserControl

    Private _idReproceso As Integer
    Private ListaValidados As New List(Of DataRow)
    Private dtDisponibles As DataTable
    Public Event LoteValidado(lotes As List(Of DataRow))

    Public Sub New(idReproceso As Integer)
        InitializeComponent()
        _idReproceso = idReproceso
        ConfigurarGrid()
    End Sub

    Private Sub ucReprocesoCalibradoValidacion_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        txtBusqueda.Focus()
        If Not Me.DesignMode Then
            CargarBinesDisponiblesReproceso()
        End If
    End Sub

    Private Sub ConfigurarGrid()
        dgvContenedores.Columns.Add("ID", "ID Bin")
        dgvContenedores.Columns.Add("Reproceso", "ID Reproceso")
        dgvContenedores.Columns.Add("Producto", "Producto")
        dgvContenedores.Columns.Add("Variedad", "Variedad")
        dgvContenedores.Columns.Add("Calibre", "Calibre")

        Dim colEliminar As New DataGridViewButtonColumn() With {
            .Name = "Eliminar",
            .HeaderText = "Acción",
            .Text = "❌ Quitar",
            .UseColumnTextForButtonValue = True,
            .Width = 80,
            .FlatStyle = FlatStyle.Flat
        }
        dgvContenedores.Columns.Add(colEliminar)

        dgvContenedores.AllowUserToAddRows = False
        dgvContenedores.ReadOnly = False
        For Each col As DataGridViewColumn In dgvContenedores.Columns
            col.ReadOnly = True
        Next
    End Sub

    Private Sub CargarBinesDisponiblesReproceso()
        Try
            Dim sql As String = "SELECT a.id AS 'Codigo', prod.nombre AS Producto, v.nombre AS Variedad, cal.nombre AS Calibre " &
                                "FROM contenedores a " &
                                "JOIN reprocesos_bines_origen rbo ON a.id = rbo.contenedores_id " &
                                "JOIN productos prod ON a.productos_id = prod.id " &
                                "JOIN variedades v ON a.variedades_id = v.id " &
                                "JOIN calibres cal ON a.calibres_id = cal.id " &
                                "WHERE rbo.reprocesos_id = @idRepro AND a.estados_contenedores_id = @estRepro"

            dtDisponibles = ObtenerDatos(sql, {New MySqlParameter("@idRepro", _idReproceso),
                                               New MySqlParameter("@estRepro", CObj(EstadoEnReproceso))})

            If dtDisponibles IsNot Nothing Then
                dgvDisponibles.DataSource = dtDisponibles
                dgvDisponibles.AllowUserToAddRows = False
                dgvDisponibles.ReadOnly = True
                dgvDisponibles.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
                dgvDisponibles.ClearSelection()
            End If
        Catch ex As Exception
            MessageBox.Show("Error al cargar bines del reproceso: " & ex.Message)
        End Try
    End Sub

    Private Sub txtBusqueda_KeyDown(sender As Object, e As KeyEventArgs) Handles txtBusqueda.KeyDown
        If e.KeyCode = Keys.Enter Then
            If String.IsNullOrWhiteSpace(txtBusqueda.Text) Then Return

            If ListaValidados.Count >= 3 Then
                MessageBox.Show("Has alcanzado el límite máximo de 3 contenedores por ciclo.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information)
                txtBusqueda.Clear()
                Return
            End If

            Dim idActual As String = txtBusqueda.Text.Trim()
            If ListaValidados.Any(Function(row) row("id").ToString() = idActual) Then
                MessageBox.Show("Este ticket ya está en la lista actual.", "Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtBusqueda.Clear()
                Return
            End If

            If Not Me.DesignMode Then
                Try
                    Dim sql As String = "SELECT c.id, rbo.reprocesos_id AS proceso, prod.nombre AS producto, v.nombre AS variedad, cal.nombre AS calibre " &
                                        "FROM contenedores c " &
                                        "JOIN reprocesos_bines_origen rbo ON c.id = rbo.contenedores_id " &
                                        "JOIN productos prod ON c.productos_id = prod.id " &
                                        "JOIN variedades v ON c.variedades_id = v.id " &
                                        "JOIN calibres cal ON c.calibres_id = cal.id " &
                                        "WHERE c.id = @id AND rbo.reprocesos_id = @idRepro AND c.estados_contenedores_id = @estRepro;"

                    Dim dt = ObtenerDatos(sql, {New MySqlParameter("@id", idActual), New MySqlParameter("@idRepro", _idReproceso),
                                                New MySqlParameter("@estRepro", CObj(EstadoEnReproceso))})

                    If dt IsNot Nothing AndAlso dt.Rows.Count > 0 Then
                        Dim row = dt.Rows(0)
                        ListaValidados.Add(row)
                        dgvContenedores.Rows.Add(row("id"), row("proceso"), row("producto"), row("variedad"), row("calibre"))
                        btnProcederPesaje.Enabled = True

                        If dtDisponibles IsNot Nothing Then
                            Dim filas() As DataRow = dtDisponibles.Select("[Codigo] = " & idActual)
                            For Each filaEncontrada In filas
                                dtDisponibles.Rows.Remove(filaEncontrada)
                            Next
                        End If
                    Else
                        MessageBox.Show("No encontrado o no pertenece a este reproceso.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If

                    txtBusqueda.Clear()
                    txtBusqueda.Focus()
                Catch ex As Exception
                    MessageBox.Show("Error: " & ex.Message)
                End Try
            End If
        End If
    End Sub

    Private Sub dgvContenedores_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvContenedores.CellContentClick
        If e.RowIndex >= 0 AndAlso dgvContenedores.Columns(e.ColumnIndex).Name = "Eliminar" Then
            Dim idEliminar As String = dgvContenedores.Rows(e.RowIndex).Cells("ID").Value.ToString()
            Dim filaParaBorrar = ListaValidados.FirstOrDefault(Function(row) row("id").ToString() = idEliminar)
            If filaParaBorrar IsNot Nothing Then
                ListaValidados.Remove(filaParaBorrar)
                CargarBinesDisponiblesReproceso()
            End If
            dgvContenedores.Rows.RemoveAt(e.RowIndex)
            btnProcederPesaje.Enabled = (ListaValidados.Count > 0)
            txtBusqueda.Focus()
        End If
    End Sub

    Private Sub btnProcederPesaje_Click(sender As Object, e As EventArgs) Handles btnProcederPesaje.Click
        If ListaValidados.Count > 0 Then
            RaiseEvent LoteValidado(ListaValidados)
        End If
    End Sub
End Class