Imports System.Drawing
Imports System.Text.RegularExpressions
Imports System.Windows.Forms

' =====================================================================
' PANTALLA "HISTORIAL DE BIN" (solo consulta, no modifica nada)
' Se construye por código: NO necesita diseñador ni archivo .Designer.vb.
'
'  Se escanea o escribe el código de un bin y se ve:
'   - Sus datos actuales (producto, calibre, ubicación, estado, kilos).
'   - Historial: todos sus movimientos, del más antiguo al más reciente,
'     con los kilos que entraron o salieron y el neto que quedó.
'   - Composición: de qué recepciones viene la fruta que tiene hoy.
'   - Guías: las guías de despacho en que estuvo.
'  Doble clic en "Desde bin #…" / "Hacia bin #…" abre el historial de ese
'  otro bin; "Volver" regresa al anterior.
' =====================================================================
Public Class ucHistorialBin
    Inherits UserControl

    Private txtCodigo As TextBox
    Private btnVolver As Button
    Private lblTitulo As Label
    Private lblLinea2 As Label
    Private lblLinea3 As Label
    Private tabs As TabControl
    Private tabHistorial As TabPage
    Private tabComposicion As TabPage
    Private tabGuias As TabPage
    Private dgvHistorial As DataGridView
    Private dgvComposicion As DataGridView
    Private dgvGuias As DataGridView

    Private _binActual As Integer
    Private ReadOnly _anteriores As New Stack(Of Integer)

    Private Shared ReadOnly FuenteNormal As New Font("Segoe UI", 12)
    Private Shared ReadOnly FuenteBoton As New Font("Segoe UI", 13, FontStyle.Bold)
    Private Shared ReadOnly FuenteGrande As New Font("Segoe UI", 18, FontStyle.Bold)
    Private Shared ReadOnly FuenteNegrita As New Font("Segoe UI", 12, FontStyle.Bold)
    Private Shared ReadOnly FuenteEnlace As New Font("Segoe UI", 12, FontStyle.Underline)
    Private Shared ReadOnly RegexBin As New Regex("bin #(\d+)", RegexOptions.IgnoreCase)

    Public Sub New()
        ConstruirUI()
    End Sub

    ' =================================================================
    ' CONSTRUCCIÓN DE LA INTERFAZ
    ' =================================================================
    Private Function Boton(padre As Control, texto As String, x As Integer, y As Integer,
                           ancho As Integer, alto As Integer, alClick As EventHandler) As Button
        Dim b As New Button With {.Text = texto, .Location = New Point(x, y), .Size = New Size(ancho, alto),
                                  .Font = FuenteBoton, .FlatStyle = FlatStyle.Flat, .BackColor = Color.White}
        AddHandler b.Click, alClick
        padre.Controls.Add(b)
        Return b
    End Function

    Private Function Grilla() As DataGridView
        Dim g As New DataGridView With {
            .Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False, .AllowUserToResizeRows = False, .RowHeadersVisible = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .MultiSelect = False,
            .BackgroundColor = Color.White, .Font = FuenteNormal, .BorderStyle = BorderStyle.None
        }
        g.RowTemplate.Height = 34
        g.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 12, FontStyle.Bold)
        g.ColumnHeadersHeight = 40
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        Return g
    End Function

    Private Sub ConstruirUI()
        Me.Font = FuenteNormal

        Dim raiz As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 3}
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 75))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 125))
        raiz.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.Controls.Add(raiz)

        ' ---------- Búsqueda ----------
        Dim pnlTop As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(30, 45, 60)}
        pnlTop.Controls.Add(New Label With {.Text = "Código del bin:", .Location = New Point(15, 22), .AutoSize = True,
                                            .ForeColor = Color.White, .Font = FuenteBoton})
        txtCodigo = New TextBox With {.Location = New Point(175, 15), .Width = 180, .Font = New Font("Segoe UI", 18)}
        AddHandler txtCodigo.KeyDown, Sub(s, e)
                                          If e.KeyCode = Keys.Enter Then
                                              e.SuppressKeyPress = True
                                              BuscarEscrito()
                                          End If
                                      End Sub
        pnlTop.Controls.Add(txtCodigo)
        Boton(pnlTop, "Buscar", 370, 13, 130, 48, Sub(s, e) BuscarEscrito())
        btnVolver = Boton(pnlTop, "← Volver", 515, 13, 150, 48, Sub(s, e) Volver())
        btnVolver.Enabled = False
        raiz.Controls.Add(pnlTop, 0, 0)

        ' ---------- Datos actuales ----------
        Dim pnlDatos As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(240, 244, 248)}
        lblTitulo = New Label With {.Location = New Point(15, 10), .AutoSize = True, .Font = FuenteGrande,
                                    .Text = "Escanee o escriba el código de un bin"}
        lblLinea2 = New Label With {.Location = New Point(17, 52), .AutoSize = True, .Font = FuenteNormal}
        lblLinea3 = New Label With {.Location = New Point(17, 82), .AutoSize = True,
                                    .Font = New Font("Segoe UI", 12, FontStyle.Bold)}
        pnlDatos.Controls.AddRange(New Control() {lblTitulo, lblLinea2, lblLinea3})
        raiz.Controls.Add(pnlDatos, 0, 1)

        ' ---------- Pestañas ----------
        tabs = New TabControl With {.Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 13, FontStyle.Bold),
                                    .SizeMode = TabSizeMode.Fixed, .ItemSize = New Size(240, 50)}
        tabHistorial = New TabPage("Historial") With {.Font = FuenteNormal}
        tabComposicion = New TabPage("Composición") With {.Font = FuenteNormal}
        tabGuias = New TabPage("Guías") With {.Font = FuenteNormal}

        dgvHistorial = Grilla()
        AddHandler dgvHistorial.CellDoubleClick, AddressOf dgvHistorial_CellDoubleClick
        AddHandler dgvHistorial.CellFormatting, AddressOf dgvHistorial_CellFormatting
        dgvComposicion = Grilla()
        dgvGuias = Grilla()
        tabHistorial.Controls.Add(dgvHistorial)
        tabComposicion.Controls.Add(dgvComposicion)
        tabGuias.Controls.Add(dgvGuias)
        tabs.TabPages.AddRange(New TabPage() {tabHistorial, tabComposicion, tabGuias})
        raiz.Controls.Add(tabs, 0, 2)
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        txtCodigo.Focus()
    End Sub

    ' =================================================================
    ' BÚSQUEDA Y NAVEGACIÓN
    ' =================================================================
    Private Sub BuscarEscrito()
        Dim id As Integer
        If Not Integer.TryParse(txtCodigo.Text.Trim(), id) OrElse id <= 0 Then
            MessageBox.Show("El código no es válido.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return
        End If
        ' Una búsqueda nueva empieza un recorrido nuevo
        _anteriores.Clear()
        Mostrar(id)
    End Sub

    Private Sub Volver()
        If _anteriores.Count = 0 Then Return
        Mostrar(_anteriores.Pop())
    End Sub

    ' Abre otro bin desde el detalle, recordando el actual para "Volver"
    Private Sub IrABin(id As Integer)
        If id = _binActual Then Return
        Dim previo = _binActual
        If Mostrar(id) AndAlso previo > 0 Then _anteriores.Push(previo)
        btnVolver.Enabled = _anteriores.Count > 0
    End Sub

    Private Function Mostrar(id As Integer) As Boolean
        Try
            Dim cab = RepositorioHistorialBin.Cabecera(id)
            If cab Is Nothing Then
                MessageBox.Show($"El bin {id} no existe.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                txtCodigo.SelectAll()
                Return False
            End If
            _binActual = id
            txtCodigo.Text = id.ToString()
            txtCodigo.SelectAll()
            MostrarCabecera(cab)
            MostrarHistorial(RepositorioHistorialBin.Movimientos(id))
            MostrarComposicion(RepositorioHistorialBin.Composicion(id))
            MostrarGuias(RepositorioHistorialBin.Guias(id))
            btnVolver.Enabled = _anteriores.Count > 0
            Return True
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return False
        End Try
    End Function

    ' =================================================================
    ' MOSTRAR DATOS
    ' =================================================================
    Private Shared Function Texto(v As Object) As String
        Return If(v Is Nothing OrElse IsDBNull(v), "", v.ToString())
    End Function

    Private Shared Function Kg(v As Object) As String
        Return If(v Is Nothing OrElse IsDBNull(v), "-", Convert.ToDecimal(v).ToString("N2"))
    End Function

    Private Sub MostrarCabecera(c As DataRow)
        lblTitulo.Text = $"BIN #{c("id")}  ·  {Texto(c("producto"))} {Texto(c("variedad"))}  ·  Calibre {Texto(c("calibre"))}"

        Dim activo = IsDBNull(c("activo")) OrElse Convert.ToInt32(c("activo")) = 1
        lblLinea2.Text = $"{Texto(c("tipo_contenedor"))} (tara {Kg(c("tara"))} kg)  ·  Ubicación: {Texto(c("ubicacion"))}  ·  " &
                         $"Estado: {Texto(c("estado_nombre"))}  ·  {If(activo, "Activo", "Inactivo / fuera de inventario")}"
        lblLinea2.ForeColor = If(activo, Color.Black, Color.Firebrick)

        Dim registro = ""
        If Not IsDBNull(c("fecha_registro")) Then
            registro = Convert.ToDateTime(c("fecha_registro")).ToString("dd-MM-yyyy")
            If Not IsDBNull(c("hora_registro")) Then registro &= " " & Strings.Left(Texto(c("hora_registro")), 5)
        End If
        lblLinea3.Text = $"Bruto {Kg(c("kilos_brutos"))} kg  |  Neto {Kg(c("kilos_netos"))} kg  ·  " &
                         $"Registrado {registro}  ·  Recepción de origen #{Texto(c("recepciones_id"))}  ·  Ciclo {Texto(c("ciclo"))}"
    End Sub

    Private Sub MostrarHistorial(dt As DataTable)
        dgvHistorial.DataSource = Nothing
        dgvHistorial.Columns.Clear()
        dgvHistorial.DataSource = dt
        Configurar(dgvHistorial, {
            ("fecha", "Fecha", 14, ""),
            ("movimiento", "Movimiento", 23, ""),
            ("kilos", "Kilos", 8, "+#,##0.00;-#,##0.00;0.00"),
            ("neto", "Neto queda", 9, "N2"),
            ("bruto", "Bruto", 8, "N2"),
            ("ubicacion", "Ubicación", 11, ""),
            ("estado", "Estado", 13, ""),
            ("detalle", "Detalle", 14, ""),
            ("usuario", "Usuario", 6, "")})
        tabHistorial.Text = $"Historial ({dt.Rows.Count})"
        ' Lo más reciente queda a la vista
        If dgvHistorial.Rows.Count > 0 Then
            Dim ultima = dgvHistorial.Rows.Count - 1
            dgvHistorial.FirstDisplayedScrollingRowIndex = ultima
            dgvHistorial.Rows(ultima).Selected = True
        End If
    End Sub

    Private Sub MostrarComposicion(dt As DataTable)
        dgvComposicion.DataSource = Nothing
        dgvComposicion.Columns.Clear()
        dgvComposicion.DataSource = dt
        Configurar(dgvComposicion, {
            ("recepcion", "Recepción", 10, ""),
            ("fecha", "Fecha", 12, ""),
            ("tipo_recepcion", "Tipo", 20, ""),
            ("productor", "Productor / dueño", 40, ""),
            ("kilos", "Kilos netos", 12, "N2")})
        tabComposicion.Text = $"Composición ({dt.Rows.Count})"
    End Sub

    Private Sub MostrarGuias(dt As DataTable)
        dgvGuias.DataSource = Nothing
        dgvGuias.Columns.Clear()
        dgvGuias.DataSource = dt
        Configurar(dgvGuias, {
            ("numero", "N° guía", 8, ""),
            ("guia_id", "Id", 6, ""),
            ("estado", "Estado", 10, ""),
            ("tipo_salida", "Tipo de salida", 14, ""),
            ("fecha_guia", "Fecha guía", 10, ""),
            ("destinatario", "Destinatario", 22, ""),
            ("kilos", "Kilos netos", 9, "N2"),
            ("fecha_emision", "Emitida", 11, ""),
            ("fecha_anulacion", "Anulada", 11, "")})
        tabGuias.Text = $"Guías ({dt.Rows.Count})"
    End Sub

    ' Muestra solo las columnas indicadas, en ese orden, con su título, peso y formato
    Private Sub Configurar(g As DataGridView, columnas As (Nombre As String, Titulo As String, Peso As Single, Formato As String)())
        For Each col As DataGridViewColumn In g.Columns
            col.Visible = False
        Next
        Dim orden = 0
        For Each c In columnas
            If Not g.Columns.Contains(c.Nombre) Then Continue For
            Dim col = g.Columns(c.Nombre)
            col.Visible = True
            col.HeaderText = c.Titulo
            col.FillWeight = c.Peso
            col.DisplayIndex = orden
            col.SortMode = DataGridViewColumnSortMode.NotSortable
            If c.Formato <> "" Then
                col.DefaultCellStyle.Format = c.Formato
                If c.Formato.StartsWith("N") OrElse c.Formato.Contains("#") Then
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
                End If
            End If
            orden += 1
        Next
    End Sub

    ' Kilos que entran en verde, kilos que salen en rojo; los enlaces a otro bin en azul
    Private Sub dgvHistorial_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.RowIndex < 0 Then Return
        Dim nombre = dgvHistorial.Columns(e.ColumnIndex).Name
        If nombre = "kilos" AndAlso e.Value IsNot Nothing AndAlso Not IsDBNull(e.Value) Then
            Dim k = Convert.ToDecimal(e.Value)
            e.CellStyle.ForeColor = If(k > 0, Color.ForestGreen, If(k < 0, Color.Firebrick, Color.Black))
            e.CellStyle.Font = FuenteNegrita
        ElseIf nombre = "detalle" AndAlso RegexBin.IsMatch(Texto(e.Value)) Then
            e.CellStyle.ForeColor = Color.RoyalBlue
            e.CellStyle.Font = FuenteEnlace
        End If
    End Sub

    Private Sub dgvHistorial_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 Then Return
        Dim m = RegexBin.Match(Texto(dgvHistorial.Rows(e.RowIndex).Cells("detalle").Value))
        If m.Success Then IrABin(Integer.Parse(m.Groups(1).Value))
    End Sub

End Class
