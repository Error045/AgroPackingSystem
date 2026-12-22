Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

' =====================================================================
' PANTALLA "GUÍA DE DESPACHO" (se construye por código, sin diseñador)
' Uso:  panelContenedor.Controls.Add(New ucGuiaDespacho With {.Dock = DockStyle.Fill})
' =====================================================================
Public Class ucGuiaDespacho
    Inherits UserControl

    Private _guiaId As Integer = 0
    Private _estado As String = ""        ' "", BORRADOR, EMITIDA, ANULADA

    ' --- Apertura de guías ---
    Private btnNueva As Button
    Private cmbBorradores As ComboBox
    Private btnAbrir As Button
    Private txtNumero As TextBox
    Private btnVer As Button

    ' --- Cabecera ---
    Private cmbTipo As ComboBox
    Private cmbDestinatario As ComboBox
    Private dtpFecha As DateTimePicker
    Private txtTransportista As TextBox
    Private txtPatente As TextBox
    Private txtChofer As TextBox
    Private txtObs As TextBox
    Private lblEstado As Label
    Private btnGuardarCab As Button

    ' --- Escaneo y detalle ---
    Private txtCodigoBin As TextBox
    Private btnAgregar As Button
    Private btnQuitar As Button
    Private lblAdvertencias As Label
    Private dgvBins As DataGridView

    ' --- Acciones finales ---
    Private lblResumen As Label
    Private btnEmitir As Button
    Private btnAnular As Button

    ' =================================================================
    ' CONSTRUCCIÓN DE LA INTERFAZ
    ' =================================================================
    Public Sub New()
        MyBase.New()
        ConstruirUI()
    End Sub

    Private Function Etiqueta(padre As Control, texto As String, x As Integer, y As Integer) As Label
        Dim l As New Label With {.Text = texto, .Location = New Point(x, y), .AutoSize = True}
        padre.Controls.Add(l)
        Return l
    End Function

    Private Function Caja(padre As Control, x As Integer, y As Integer, ancho As Integer) As TextBox
        Dim t As New TextBox With {.Location = New Point(x, y), .Width = ancho}
        padre.Controls.Add(t)
        Return t
    End Function

    Private Function Combo(padre As Control, x As Integer, y As Integer, ancho As Integer) As ComboBox
        Dim c As New ComboBox With {.Location = New Point(x, y), .Width = ancho,
                                    .DropDownStyle = ComboBoxStyle.DropDownList}
        padre.Controls.Add(c)
        Return c
    End Function

    Private Function Boton(padre As Control, texto As String, x As Integer, y As Integer,
                           ancho As Integer, alClick As EventHandler) As Button
        Dim b As New Button With {.Text = texto, .Location = New Point(x, y), .Size = New Size(ancho, 30)}
        AddHandler b.Click, alClick
        padre.Controls.Add(b)
        Return b
    End Function

    Private Sub ConstruirUI()
        Me.Font = New Font("Segoe UI", 10)

        Dim raiz As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 5}
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 50))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 150))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 70))
        raiz.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 55))
        Me.Controls.Add(raiz)

        ' ---------- Fila 0: abrir guías ----------
        Dim pnlAbrir As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.WhiteSmoke}
        btnNueva = Boton(pnlAbrir, "Nueva guía", 10, 9, 110, AddressOf btnNueva_Click)
        Etiqueta(pnlAbrir, "Borradores:", 140, 14)
        cmbBorradores = Combo(pnlAbrir, 230, 10, 300)
        btnAbrir = Boton(pnlAbrir, "Abrir", 540, 9, 70, AddressOf btnAbrir_Click)
        Etiqueta(pnlAbrir, "Guía emitida N°:", 640, 14)
        txtNumero = Caja(pnlAbrir, 770, 10, 80)
        AddHandler txtNumero.KeyDown, AddressOf txtNumero_KeyDown
        btnVer = Boton(pnlAbrir, "Ver", 860, 9, 70, AddressOf btnVer_Click)
        raiz.Controls.Add(pnlAbrir, 0, 0)

        ' ---------- Fila 1: cabecera ----------
        Dim pnlCab As New Panel With {.Dock = DockStyle.Fill}
        Etiqueta(pnlCab, "Tipo de salida:", 10, 12)
        cmbTipo = Combo(pnlCab, 125, 8, 220)
        Etiqueta(pnlCab, "Destinatario:", 365, 12)
        cmbDestinatario = Combo(pnlCab, 460, 8, 300)
        Etiqueta(pnlCab, "Fecha:", 780, 12)
        dtpFecha = New DateTimePicker With {.Location = New Point(835, 8), .Width = 120, .Format = DateTimePickerFormat.Short}
        pnlCab.Controls.Add(dtpFecha)

        Etiqueta(pnlCab, "Transportista:", 10, 52)
        txtTransportista = Caja(pnlCab, 125, 48, 220)
        Etiqueta(pnlCab, "Patente:", 365, 52)
        txtPatente = Caja(pnlCab, 460, 48, 110)
        Etiqueta(pnlCab, "Chofer:", 590, 52)
        txtChofer = Caja(pnlCab, 650, 48, 220)

        Etiqueta(pnlCab, "Observaciones:", 10, 92)
        txtObs = Caja(pnlCab, 125, 88, 745)

        lblEstado = New Label With {.Location = New Point(10, 122), .AutoSize = True,
                                    .Font = New Font("Segoe UI", 11, FontStyle.Bold), .Text = "NUEVA GUÍA (sin guardar)"}
        pnlCab.Controls.Add(lblEstado)
        btnGuardarCab = Boton(pnlCab, "Guardar cabecera", 720, 116, 150, AddressOf btnGuardarCab_Click)
        raiz.Controls.Add(pnlCab, 0, 1)

        ' ---------- Fila 2: escaneo ----------
        Dim pnlScan As New Panel With {.Dock = DockStyle.Fill}
        Etiqueta(pnlScan, "Código del bin:", 10, 14)
        txtCodigoBin = Caja(pnlScan, 125, 8, 160)
        txtCodigoBin.Font = New Font("Segoe UI", 14)
        AddHandler txtCodigoBin.KeyDown, AddressOf txtCodigoBin_KeyDown
        btnAgregar = Boton(pnlScan, "Agregar a la guía", 300, 8, 150, AddressOf btnAgregar_Click)
        btnQuitar = Boton(pnlScan, "Quitar bin seleccionado", 460, 8, 190, AddressOf btnQuitar_Click)
        lblAdvertencias = New Label With {.Location = New Point(10, 46), .Size = New Size(900, 20),
                                          .ForeColor = Color.DarkOrange}
        pnlScan.Controls.Add(lblAdvertencias)
        raiz.Controls.Add(pnlScan, 0, 2)

        ' ---------- Fila 3: detalle ----------
        dgvBins = New DataGridView With {
            .Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False, .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .MultiSelect = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, .BackgroundColor = Color.White
        }
        raiz.Controls.Add(dgvBins, 0, 3)

        ' ---------- Fila 4: resumen y acciones ----------
        Dim pnlFin As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.WhiteSmoke}
        lblResumen = New Label With {.Location = New Point(10, 16), .AutoSize = True,
                                     .Font = New Font("Segoe UI", 11, FontStyle.Bold)}
        pnlFin.Controls.Add(lblResumen)
        btnAnular = Boton(pnlFin, "Anular guía", 700, 12, 130, AddressOf btnAnular_Click)
        btnEmitir = Boton(pnlFin, "EMITIR GUÍA", 840, 12, 150, AddressOf btnEmitir_Click)
        btnEmitir.BackColor = Color.SeaGreen
        btnEmitir.ForeColor = Color.White
        raiz.Controls.Add(pnlFin, 0, 4)
    End Sub

    ' =================================================================
    ' CARGA INICIAL
    ' =================================================================
    Private Sub ucGuiaDespacho_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Me.DesignMode Then Return
        Try
            cmbTipo.DisplayMember = "nombre"
            cmbTipo.ValueMember = "id"
            cmbTipo.DataSource = ServicioGuias.ListarTiposSalida()

            Dim personas = ServicioGuias.ListarPersonas()
            Dim vacio = personas.NewRow()
            vacio("id") = 0
            vacio("nombre") = "(sin destinatario)"
            personas.Rows.InsertAt(vacio, 0)
            cmbDestinatario.DisplayMember = "nombre"
            cmbDestinatario.ValueMember = "id"
            cmbDestinatario.DataSource = personas

            CargarBorradores()
            Aplicar()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub CargarBorradores()
        cmbBorradores.DataSource = Nothing
        cmbBorradores.DisplayMember = "texto"
        cmbBorradores.ValueMember = "id"
        cmbBorradores.DataSource = ServicioGuias.ListarBorradores()
    End Sub

    ' =================================================================
    ' ABRIR / NUEVA
    ' =================================================================
    Private Sub btnNueva_Click(sender As Object, e As EventArgs)
        _guiaId = 0
        _estado = ""
        If cmbTipo.Items.Count > 0 Then cmbTipo.SelectedIndex = 0
        If cmbDestinatario.Items.Count > 0 Then cmbDestinatario.SelectedIndex = 0
        dtpFecha.Value = Date.Today
        txtTransportista.Clear()
        txtPatente.Clear()
        txtChofer.Clear()
        txtObs.Clear()
        lblAdvertencias.Text = ""
        dgvBins.DataSource = Nothing
        Aplicar()
    End Sub

    Private Sub btnAbrir_Click(sender As Object, e As EventArgs)
        If cmbBorradores.SelectedValue Is Nothing Then
            Aviso("No hay borradores para abrir.")
            Return
        End If
        CargarGuia(Convert.ToInt32(cmbBorradores.SelectedValue))
    End Sub

    Private Sub txtNumero_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            VerEmitida()
        End If
    End Sub

    Private Sub btnVer_Click(sender As Object, e As EventArgs)
        VerEmitida()
    End Sub

    Private Sub VerEmitida()
        Dim numero As Integer
        If Not Integer.TryParse(txtNumero.Text.Trim(), numero) Then
            Aviso("Ingrese un número de guía válido.")
            Return
        End If
        Try
            Dim id = ServicioGuias.BuscarGuiaPorNumero(numero)
            If id = 0 Then
                Aviso($"No existe la guía N° {numero}.")
                Return
            End If
            CargarGuia(id)
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub CargarGuia(id As Integer)
        Try
            Dim cab = ServicioGuias.CabeceraGuia(id)
            If cab Is Nothing Then
                Aviso("La guía no existe.")
                Return
            End If
            _guiaId = id
            _estado = cab("estado").ToString()

            SeleccionarPorId(cmbTipo, Convert.ToInt64(cab("tipos_salidas_id")))
            SeleccionarPorId(cmbDestinatario, If(IsDBNull(cab("personas_id")), 0L, Convert.ToInt64(cab("personas_id"))))
            dtpFecha.Value = Convert.ToDateTime(cab("fecha_guia"))
            txtTransportista.Text = If(IsDBNull(cab("transportista")), "", cab("transportista").ToString())
            txtPatente.Text = If(IsDBNull(cab("patente")), "", cab("patente").ToString())
            txtChofer.Text = If(IsDBNull(cab("chofer")), "", cab("chofer").ToString())
            txtObs.Text = If(IsDBNull(cab("observaciones")), "", cab("observaciones").ToString())
            lblAdvertencias.Text = ""
            Aplicar()
            RefrescarDetalle()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' Los ids pueden ser Int32 o Int64 según la tabla: se comparan como Int64
    Private Sub SeleccionarPorId(cmb As ComboBox, id As Long)
        For i As Integer = 0 To cmb.Items.Count - 1
            Dim drv = TryCast(cmb.Items(i), DataRowView)
            If drv IsNot Nothing AndAlso Convert.ToInt64(drv("id")) = id Then
                cmb.SelectedIndex = i
                Return
            End If
        Next
    End Sub

    ' =================================================================
    ' CABECERA
    ' =================================================================
    Private Function GuardarCabecera() As Boolean
        If cmbTipo.SelectedValue Is Nothing Then
            Aviso("Seleccione el tipo de salida.")
            Return False
        End If
        Try
            Dim personaId = If(cmbDestinatario.SelectedValue Is Nothing, 0, Convert.ToInt32(cmbDestinatario.SelectedValue))
            _guiaId = ServicioGuias.GuardarCabecera(_guiaId, Convert.ToInt32(cmbTipo.SelectedValue), personaId,
                                                    dtpFecha.Value.Date, txtTransportista.Text, txtPatente.Text,
                                                    txtChofer.Text, txtObs.Text, UsuarioActualId)
            _estado = "BORRADOR"
            Aplicar()
            Return True
        Catch ex As Exception
            ErrorMsg(ex)
            Return False
        End Try
    End Function

    Private Sub btnGuardarCab_Click(sender As Object, e As EventArgs)
        If GuardarCabecera() Then
            CargarBorradores()
            SeleccionarPorId(cmbBorradores, _guiaId)
        End If
    End Sub

    ' =================================================================
    ' BINS
    ' =================================================================
    Private Sub txtCodigoBin_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            AgregarBin()
        End If
    End Sub

    Private Sub btnAgregar_Click(sender As Object, e As EventArgs)
        AgregarBin()
    End Sub

    Private Sub AgregarBin()
        Dim binId As Integer
        If Not Integer.TryParse(txtCodigoBin.Text.Trim(), binId) Then
            Aviso("El código del bin no es válido.")
            Return
        End If

        ' Si la guía aún no existe, se guarda la cabecera automáticamente
        If _guiaId = 0 Then
            If Not GuardarCabecera() Then Return
        End If
        If _estado <> "BORRADOR" Then
            Aviso("Solo se pueden agregar bins a una guía en borrador.")
            Return
        End If

        Try
            Dim advertencias = ServicioGuias.AgregarBin(_guiaId, binId, UsuarioActualId)
            lblAdvertencias.Text = If(advertencias.Count > 0,
                                      "⚠ " & String.Join("  |  ", advertencias.Select(Function(a) a.Mensaje)), "")
            txtCodigoBin.Clear()
            RefrescarDetalle()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "No se pudo agregar el bin", MessageBoxButtons.OK, MessageBoxIcon.Stop)
            txtCodigoBin.SelectAll()
        End Try
        txtCodigoBin.Focus()
    End Sub

    Private Sub btnQuitar_Click(sender As Object, e As EventArgs)
        If _estado <> "BORRADOR" OrElse dgvBins.CurrentRow Is Nothing Then Return
        Dim binId = Convert.ToInt32(dgvBins.CurrentRow.Cells("bin").Value)
        If MessageBox.Show($"¿Quitar el bin #{binId} de la guía?", "Confirmar",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            ServicioGuias.QuitarBin(_guiaId, binId)
            RefrescarDetalle()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub RefrescarDetalle()
        If _guiaId = 0 Then
            dgvBins.DataSource = Nothing
            ActualizarResumen(Nothing)
            Return
        End If
        Dim dt = ServicioGuias.DetalleGuia(_guiaId)
        dgvBins.DataSource = dt

        If dgvBins.Columns.Count > 0 Then
            dgvBins.Columns("bin").HeaderText = "Bin"
            dgvBins.Columns("producto").HeaderText = "Producto"
            dgvBins.Columns("variedad").HeaderText = "Variedad"
            dgvBins.Columns("calibre").HeaderText = "Calibre"
            dgvBins.Columns("ubicacion").HeaderText = "Cámara"
            dgvBins.Columns("bruto").HeaderText = "K. Brutos"
            dgvBins.Columns("tara").HeaderText = "Tara"
            dgvBins.Columns("neto").HeaderText = "K. Netos"
            dgvBins.Columns("precio").HeaderText = "Precio"
            dgvBins.Columns("valor").HeaderText = "Valor cobro"
            dgvBins.Columns("recepciones").HeaderText = "Recepciones"
            For Each nombre In {"bruto", "tara", "neto"}
                dgvBins.Columns(nombre).DefaultCellStyle.Format = "N2"
            Next
            dgvBins.Columns("precio").DefaultCellStyle.Format = "N0"
            dgvBins.Columns("valor").DefaultCellStyle.Format = "N0"
            dgvBins.Columns("bin").FillWeight = 40
            dgvBins.Columns("recepciones").FillWeight = 70
        End If

        ' Resalta los bins sin precio (en borrador)
        If _estado = "BORRADOR" Then
            For Each fila As DataGridViewRow In dgvBins.Rows
                If IsDBNull(fila.Cells("precio").Value) Then fila.DefaultCellStyle.BackColor = Color.MistyRose
            Next
        End If
        ActualizarResumen(dt)
    End Sub

    Private Sub ActualizarResumen(dt As DataTable)
        If dt Is Nothing OrElse dt.Rows.Count = 0 Then
            lblResumen.Text = "Sin bins"
            Return
        End If
        Dim neto As Decimal = 0D
        Dim valor As Decimal = 0D
        Dim sinPrecio As Integer = 0
        For Each r As DataRow In dt.Rows
            neto += Convert.ToDecimal(r("neto"))
            If Not IsDBNull(r("valor")) Then valor += Convert.ToDecimal(r("valor"))
            If IsDBNull(r("precio")) Then sinPrecio += 1
        Next
        Dim txt = $"{dt.Rows.Count} bins  ·  {neto:N2} kg netos"
        If _estado = "EMITIDA" Then txt &= $"  ·  Valor: {valor:N0}"
        If _estado = "BORRADOR" AndAlso sinPrecio > 0 Then txt &= $"  ·  ⚠ {sinPrecio} sin precio"
        lblResumen.Text = txt
    End Sub

    ' =================================================================
    ' EMITIR / ANULAR
    ' =================================================================
    Private Sub btnEmitir_Click(sender As Object, e As EventArgs)
        If _guiaId = 0 OrElse _estado <> "BORRADOR" Then Return
        ' Guarda los últimos cambios de la cabecera antes de validar
        If Not GuardarCabecera() Then Return

        Try
            Dim resultados = ServicioGuias.PrevisualizarEmision(_guiaId)

            Dim bloqueos = resultados.Where(Function(r) r.Severidad = Severidad.Bloqueo).
                                      Select(Function(r) r.Mensaje).Distinct().ToList()
            If bloqueos.Count > 0 Then
                MessageBox.Show(String.Join(vbCrLf, bloqueos), "No se puede emitir la guía",
                                MessageBoxButtons.OK, MessageBoxIcon.Stop)
                Return
            End If

            Dim advertencias = resultados.Where(Function(r) r.Severidad = Severidad.Advertencia).
                                          Select(Function(r) r.Mensaje).Distinct().ToList()
            Dim textoAdv As String = Nothing
            If advertencias.Count > 0 Then
                Dim p = String.Join(vbCrLf, advertencias) & vbCrLf & vbCrLf & "¿Emitir la guía de todos modos?"
                If MessageBox.Show(p, "Advertencias", MessageBoxButtons.YesNo,
                                   MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
                textoAdv = String.Join(" | ", advertencias)
                If textoAdv.Length > 1000 Then textoAdv = textoAdv.Substring(0, 1000)
            End If

            Dim efecto = If(ServicioGuias.SacaInventario(_guiaId),
                            "Al emitir, los bins salen del inventario y se congelan kilos y valores.",
                            "Guía interna: se congelan los kilos y los bins SIGUEN en el inventario.")
            If MessageBox.Show(efecto &
                               vbCrLf & vbCrLf & "¿Emitir la guía?", "Confirmar emisión",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

            Dim numero = ServicioGuias.Emitir(_guiaId, UsuarioActualId, textoAdv)
            MessageBox.Show($"Guía N° {numero} emitida correctamente.", "Guía emitida",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            _estado = "EMITIDA"
            txtNumero.Text = numero.ToString()
            CargarBorradores()
            Aplicar()
            RefrescarDetalle()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub btnAnular_Click(sender As Object, e As EventArgs)
        If _guiaId = 0 OrElse (_estado <> "BORRADOR" AndAlso _estado <> "EMITIDA") Then Return

        Dim motivo = Microsoft.VisualBasic.Interaction.InputBox("Motivo de la anulación:", "Anular guía", "")
        If String.IsNullOrWhiteSpace(motivo) Then Return

        Dim pregunta As String = "¿Anular este borrador?"
        If _estado = "EMITIDA" Then
            Try
                pregunta = If(ServicioGuias.SacaInventario(_guiaId),
                              "Los bins volverán al inventario. ¿Anular la guía?",
                              "Es una guía interna: los bins no cambian. ¿Anular la guía?")
            Catch ex As Exception
                ErrorMsg(ex)
                Return
            End Try
        End If
        If MessageBox.Show(pregunta, "Confirmar anulación", MessageBoxButtons.YesNo,
                           MessageBoxIcon.Warning) <> DialogResult.Yes Then Return

        Try
            ServicioGuias.Anular(_guiaId, UsuarioActualId, motivo)
            _estado = "ANULADA"
            CargarBorradores()
            Aplicar()
            RefrescarDetalle()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' HABILITAR / DESHABILITAR SEGÚN EL ESTADO
    ' =================================================================
    Private Sub Aplicar()
        Dim editable = (_estado = "" OrElse _estado = "BORRADOR")

        cmbTipo.Enabled = editable
        cmbDestinatario.Enabled = editable
        dtpFecha.Enabled = editable
        txtTransportista.Enabled = editable
        txtPatente.Enabled = editable
        txtChofer.Enabled = editable
        txtObs.Enabled = editable
        btnGuardarCab.Enabled = editable

        txtCodigoBin.Enabled = editable
        btnAgregar.Enabled = editable
        btnQuitar.Enabled = (_estado = "BORRADOR")
        btnEmitir.Enabled = (_estado = "BORRADOR")
        btnAnular.Enabled = (_estado = "BORRADOR" OrElse _estado = "EMITIDA")

        Select Case _estado
            Case ""
                lblEstado.Text = "NUEVA GUÍA (sin guardar)"
                lblEstado.ForeColor = Color.DimGray
            Case "BORRADOR"
                lblEstado.Text = $"BORRADOR #{_guiaId}"
                lblEstado.ForeColor = Color.DarkOrange
            Case "EMITIDA"
                lblEstado.Text = $"EMITIDA  ·  Guía N° {txtNumeroEmitida()}"
                lblEstado.ForeColor = Color.SeaGreen
            Case "ANULADA"
                lblEstado.Text = "ANULADA"
                lblEstado.ForeColor = Color.Firebrick
        End Select
    End Sub

    ' Número de la guía actual (si está emitida)
    Private Function txtNumeroEmitida() As String
        Try
            Dim cab = ServicioGuias.CabeceraGuia(_guiaId)
            If cab IsNot Nothing AndAlso Not IsDBNull(cab("numero")) Then Return cab("numero").ToString()
        Catch
        End Try
        Return "?"
    End Function

    ' =================================================================
    ' UTILIDADES
    ' =================================================================
    Private Sub Aviso(texto As String)
        MessageBox.Show(texto, "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
    End Sub

    Private Sub ErrorMsg(ex As Exception)
        MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Class
