Imports System.Drawing
Imports System.Globalization
Imports System.Linq
Imports System.Windows.Forms

' =====================================================================
' PANTALLA "BIN ACTIVO"
' Se construye por código: NO necesita diseñador ni archivo .Designer.vb.
' Uso:  panelContenedor.Controls.Add(New ucBinActivo With {.Dock = DockStyle.Fill})
' =====================================================================
Public Class ucBinActivo
    Inherits UserControl

    ' --- Estado ---
    Private _bin As ResumenBin      ' bin con el que se trabaja
    Private _otro As ResumenBin     ' bin contraparte (relleno / traspaso)

    ' --- Controles ---
    Private txtCodigo As TextBox
    Private btnBuscar As Button
    Private lblTitulo As Label
    Private lblDetalle As Label
    Private lblKilos As Label

    Private gbRepesaje As GroupBox
    Private lblBascula As Label
    Private btnTomarPeso As Button
    Private txtBruto As TextBox
    Private btnRepesar As Button

    Private gbRelleno As GroupBox
    Private txtCodigoOtro As TextBox
    Private btnBuscarOtro As Button
    Private lblOtro As Label
    Private rbRecibir As RadioButton
    Private rbAportar As RadioButton
    Private txtKilos As TextBox
    Private btnCalcular As Button
    Private btnTrasvasar As Button

    Private gbUbicacion As GroupBox
    Private cmbUbicacion As ComboBox
    Private btnUbicar As Button

    Private dgvLog As DataGridView
    Private WithEvents tmrBascula As System.Windows.Forms.Timer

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

    Private Function Boton(padre As Control, texto As String, x As Integer, y As Integer,
                           ancho As Integer, alClick As EventHandler) As Button
        Dim b As New Button With {.Text = texto, .Location = New Point(x, y), .Size = New Size(ancho, 32)}
        AddHandler b.Click, alClick
        padre.Controls.Add(b)
        Return b
    End Function

    Private Sub ConstruirUI()
        Me.Font = New Font("Segoe UI", 10)

        Dim raiz As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4}
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 60))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 110))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 285))
        raiz.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.Controls.Add(raiz)

        ' ---------- Fila 0: búsqueda ----------
        Dim pnlTop As New Panel With {.Dock = DockStyle.Fill}
        Etiqueta(pnlTop, "Código del bin:", 10, 20)
        txtCodigo = Caja(pnlTop, 140, 12, 200)
        txtCodigo.Font = New Font("Segoe UI", 14)
        AddHandler txtCodigo.KeyDown, AddressOf txtCodigo_KeyDown
        btnBuscar = Boton(pnlTop, "Buscar", 355, 12, 100, AddressOf btnBuscar_Click)
        raiz.Controls.Add(pnlTop, 0, 0)

        ' ---------- Fila 1: datos del bin ----------
        Dim pnlInfo As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.WhiteSmoke}
        lblTitulo = New Label With {.Location = New Point(10, 8), .AutoSize = True,
                                    .Font = New Font("Segoe UI", 18, FontStyle.Bold),
                                    .Text = "Escanee o digite el código de un bin"}
        lblDetalle = New Label With {.Location = New Point(12, 50), .AutoSize = True}
        lblKilos = New Label With {.Location = New Point(12, 78), .AutoSize = True,
                                   .Font = New Font("Segoe UI", 12, FontStyle.Bold)}
        pnlInfo.Controls.AddRange(New Control() {lblTitulo, lblDetalle, lblKilos})
        raiz.Controls.Add(pnlInfo, 0, 1)

        ' ---------- Fila 2: acciones ----------
        Dim acciones As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1}
        acciones.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.33F))
        acciones.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.34F))
        acciones.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.33F))

        ' 1. Repesaje
        gbRepesaje = New GroupBox With {.Text = "1. Repesar bin", .Dock = DockStyle.Fill, .Enabled = False}
        lblBascula = New Label With {.Location = New Point(10, 28), .AutoSize = True,
                                     .Font = New Font("Segoe UI", 14, FontStyle.Bold),
                                     .Text = "Báscula: --- kg"}
        gbRepesaje.Controls.Add(lblBascula)
        btnTomarPeso = Boton(gbRepesaje, "Tomar peso de báscula", 10, 75, 220, AddressOf btnTomarPeso_Click)
        Etiqueta(gbRepesaje, "Peso bruto a registrar (kg):", 10, 125)
        txtBruto = Caja(gbRepesaje, 10, 150, 130)
        btnRepesar = Boton(gbRepesaje, "Registrar repesaje", 10, 195, 220, AddressOf btnRepesar_Click)
        acciones.Controls.Add(gbRepesaje, 0, 0)

        ' 2. Relleno / traspaso
        gbRelleno = New GroupBox With {.Text = "2. Rellenar / traspasar entre bins", .Dock = DockStyle.Fill, .Enabled = False}
        Etiqueta(gbRelleno, "Código del otro bin:", 10, 25)
        txtCodigoOtro = Caja(gbRelleno, 10, 48, 150)
        AddHandler txtCodigoOtro.KeyDown, AddressOf txtCodigoOtro_KeyDown
        btnBuscarOtro = Boton(gbRelleno, "Cargar", 170, 46, 100, AddressOf btnBuscarOtro_Click)
        lblOtro = New Label With {.Location = New Point(10, 85), .Size = New Size(300, 45),
                                  .ForeColor = Color.DarkSlateGray}
        gbRelleno.Controls.Add(lblOtro)
        rbRecibir = New RadioButton With {.Text = "Este bin RECIBE fruta del otro", .Location = New Point(10, 135),
                                          .Width = 300, .Checked = True}
        rbAportar = New RadioButton With {.Text = "Este bin ENTREGA fruta al otro", .Location = New Point(10, 160),
                                          .Width = 300}
        gbRelleno.Controls.Add(rbRecibir)
        gbRelleno.Controls.Add(rbAportar)
        Etiqueta(gbRelleno, "Kilos netos:", 10, 198)
        txtKilos = Caja(gbRelleno, 100, 194, 80)
        btnCalcular = Boton(gbRelleno, "Con báscula", 190, 192, 110, AddressOf btnCalcular_Click)
        btnTrasvasar = Boton(gbRelleno, "Ejecutar traspaso", 10, 235, 290, AddressOf btnTrasvasar_Click)
        acciones.Controls.Add(gbRelleno, 1, 0)

        ' 3. Ubicación
        gbUbicacion = New GroupBox With {.Text = "3. Ubicar bin", .Dock = DockStyle.Fill, .Enabled = False}
        Etiqueta(gbUbicacion, "Cámara destino:", 10, 28)
        cmbUbicacion = New ComboBox With {.Location = New Point(10, 52), .Width = 290,
                                          .DropDownStyle = ComboBoxStyle.DropDownList}
        gbUbicacion.Controls.Add(cmbUbicacion)
        btnUbicar = Boton(gbUbicacion, "Mover a esta cámara", 10, 95, 220, AddressOf btnUbicar_Click)
        acciones.Controls.Add(gbUbicacion, 2, 0)

        raiz.Controls.Add(acciones, 0, 2)

        ' ---------- Fila 3: registro de la sesión ----------
        dgvLog = New DataGridView With {
            .Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False, .RowHeadersVisible = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .BackgroundColor = Color.White
        }
        dgvLog.Columns.Add("hora", "Hora")
        dgvLog.Columns.Add("bin", "Bin")
        dgvLog.Columns.Add("accion", "Acción")
        dgvLog.Columns.Add("detalle", "Detalle")
        dgvLog.Columns("hora").FillWeight = 12
        dgvLog.Columns("bin").FillWeight = 10
        dgvLog.Columns("accion").FillWeight = 20
        dgvLog.Columns("detalle").FillWeight = 58
        raiz.Controls.Add(dgvLog, 0, 3)

        tmrBascula = New System.Windows.Forms.Timer With {.Interval = 500}
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing AndAlso tmrBascula IsNot Nothing Then tmrBascula.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    ' =================================================================
    ' CARGA INICIAL Y BÁSCULA
    ' =================================================================
    Private Sub ucBinActivo_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Me.DesignMode Then Return
        CargarUbicaciones()
        tmrBascula.Start()
        txtCodigo.Focus()
    End Sub

    Private Sub tmrBascula_Tick(sender As Object, e As EventArgs) Handles tmrBascula.Tick
        Try
            lblBascula.Text = $"Báscula: {PesoBascula():N2} kg"
        Catch
            lblBascula.Text = "Báscula: sin lectura"
        End Try
    End Sub

    ' PesoActual de tu BasculaManager (Double)
    Private Function PesoBascula() As Decimal
        Return Math.Round(Convert.ToDecimal(BasculaManager.Instancia.PesoActual), 2)
    End Function

    Private Sub CargarUbicaciones()
        Try
            Dim dt = RepositorioBins.ListarUbicaciones()
            cmbUbicacion.DataSource = Nothing
            cmbUbicacion.DisplayMember = "DisplayName"
            cmbUbicacion.ValueMember = "id"
            cmbUbicacion.DataSource = dt
        Catch ex As Exception
            MessageBox.Show("Error al cargar ubicaciones: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =================================================================
    ' BÚSQUEDA DEL BIN ACTIVO
    ' =================================================================
    Private Sub txtCodigo_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            BuscarBin()
        End If
    End Sub

    Private Sub btnBuscar_Click(sender As Object, e As EventArgs)
        BuscarBin()
    End Sub

    Private Sub BuscarBin()
        Dim id As Integer
        If Not Integer.TryParse(txtCodigo.Text.Trim(), id) Then
            Aviso("El código no es válido.")
            Return
        End If

        Try
            Dim r = RepositorioBins.ObtenerResumen(id)
            If r Is Nothing Then
                Aviso($"El bin {id} no existe.")
                Return
            End If
            If Not r.Activo Then
                Aviso($"El bin {id} está inactivo.")
                Return
            End If

            _bin = r
            _otro = Nothing
            txtBruto.Clear()
            txtKilos.Clear()
            txtCodigoOtro.Clear()
            lblOtro.Text = ""
            MostrarBin()
            gbRepesaje.Enabled = True
            gbRelleno.Enabled = True
            gbUbicacion.Enabled = True
            txtCodigo.SelectAll()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub MostrarBin()
        lblTitulo.Text = $"BIN #{_bin.Id}  ·  {_bin.Producto} {_bin.Variedad}"
        lblDetalle.Text = $"Calibre {_bin.Calibre}   ·   Cámara: {_bin.Ubicacion}   ·   Estado: {_bin.Estado}   ·   Ciclo {_bin.Ciclo}"
        lblKilos.Text = $"Bruto {_bin.Bruto:N2} kg   |   Tara {_bin.Tara:N2} kg   |   Neto {_bin.Neto:N2} kg"
    End Sub

    Private Sub RecargarBin()
        If _bin Is Nothing Then Return
        Dim r = RepositorioBins.ObtenerResumen(_bin.Id)
        If r IsNot Nothing Then
            _bin = r
            MostrarBin()
        End If
    End Sub

    ' =================================================================
    ' 1. REPESAJE
    ' =================================================================
    Private Sub btnTomarPeso_Click(sender As Object, e As EventArgs)
        Try
            txtBruto.Text = PesoBascula().ToString("F2", CultureInfo.InvariantCulture)
        Catch ex As Exception
            Aviso("No se pudo leer la báscula: " & ex.Message)
        End Try
    End Sub

    Private Sub btnRepesar_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing Then Return

        Dim bruto As Decimal
        If Not LeerDecimal(txtBruto.Text, bruto) OrElse bruto <= 0 Then
            Aviso("Ingrese un peso bruto válido (use 'Tomar peso de báscula').")
            Return
        End If

        Dim netoNuevo = bruto - _bin.Tara
        Dim dif = netoNuevo - _bin.Neto
        Dim pregunta = $"Bin #{_bin.Id}" & vbCrLf &
                       $"Neto registrado: {_bin.Neto:N2} kg" & vbCrLf &
                       $"Neto nuevo: {netoNuevo:N2} kg  (diferencia {dif:N2} kg)" & vbCrLf & vbCrLf &
                       "¿Registrar el repesaje?"
        If MessageBox.Show(pregunta, "Confirmar repesaje", MessageBoxButtons.YesNo,
                           MessageBoxIcon.Question) <> DialogResult.Yes Then Return

        Try
            Dim merma = ServicioMovimientos.Repesar(_bin.Id, bruto, UsuarioActualId)
            AgregarLog(_bin.Id, "Repesaje", $"Neto {netoNuevo:N2} kg · merma {merma:N2} kg")
            txtBruto.Clear()
            RecargarBin()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' 2. RELLENO / TRASPASO ENTRE BINS
    ' =================================================================
    Private Sub txtCodigoOtro_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            BuscarOtro()
        End If
    End Sub

    Private Sub btnBuscarOtro_Click(sender As Object, e As EventArgs)
        BuscarOtro()
    End Sub

    Private Sub BuscarOtro()
        If _bin Is Nothing Then Return
        Dim id As Integer
        If Not Integer.TryParse(txtCodigoOtro.Text.Trim(), id) Then
            Aviso("El código del otro bin no es válido.")
            Return
        End If
        If id = _bin.Id Then
            Aviso("Es el mismo bin que está trabajando.")
            Return
        End If

        Try
            Dim r = RepositorioBins.ObtenerResumen(id)
            If r Is Nothing Then
                Aviso($"El bin {id} no existe.")
                Return
            End If
            _otro = r
            MostrarOtro()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub MostrarOtro()
        If _otro Is Nothing Then
            lblOtro.Text = ""
            Return
        End If
        Dim txt = $"#{_otro.Id} · {_otro.Producto} {_otro.Variedad}" & vbCrLf &
                  $"Calibre {_otro.Calibre} · Neto {_otro.Neto:N2} kg · {_otro.Ubicacion}"
        If _bin IsNot Nothing AndAlso _bin.CalibreId <> _otro.CalibreId Then
            txt &= "   ⚠ calibre distinto"
            lblOtro.ForeColor = Color.Firebrick
        Else
            lblOtro.ForeColor = Color.DarkSlateGray
        End If
        lblOtro.Text = txt
    End Sub

    ' Calcula los kilos a partir de la báscula usando el bin activo:
    '   RECIBE : el bin ya tiene la fruta agregada  -> kilos = báscula - bruto registrado
    '   ENTREGA: el bin ya entregó la fruta         -> kilos = bruto registrado - báscula
    Private Sub btnCalcular_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing Then Return
        Try
            Dim peso = PesoBascula()
            Dim kilos As Decimal = If(rbRecibir.Checked, peso - _bin.Bruto, _bin.Bruto - peso)
            If kilos <= 0 Then
                Aviso("La báscula no muestra una variación coherente con la opción elegida." & vbCrLf &
                      $"Peso en báscula: {peso:N2} kg · bruto registrado: {_bin.Bruto:N2} kg")
                Return
            End If
            txtKilos.Text = kilos.ToString("F2", CultureInfo.InvariantCulture)
        Catch ex As Exception
            Aviso("No se pudo leer la báscula: " & ex.Message)
        End Try
    End Sub

    Private Sub btnTrasvasar_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing OrElse _otro Is Nothing Then
            Aviso("Cargue el bin activo y el otro bin.")
            Return
        End If

        Dim kilos As Decimal
        If Not LeerDecimal(txtKilos.Text, kilos) OrElse kilos <= 0 Then
            Aviso("Ingrese los kilos netos a traspasar.")
            Return
        End If

        Dim idOrigen = If(rbRecibir.Checked, _otro.Id, _bin.Id)
        Dim idDestino = If(rbRecibir.Checked, _bin.Id, _otro.Id)

        Try
            ' 1) Validación previa (no guarda nada)
            Dim resultados = ServicioMovimientos.Previsualizar(idOrigen, idDestino, kilos)

            Dim bloqueos = resultados.Where(Function(r) r.Severidad = Severidad.Bloqueo).
                                      Select(Function(r) r.Mensaje).ToList()
            If bloqueos.Count > 0 Then
                MessageBox.Show(String.Join(vbCrLf, bloqueos), "No se puede realizar el traspaso",
                                MessageBoxButtons.OK, MessageBoxIcon.Stop)
                Return
            End If

            Dim advertencias = resultados.Where(Function(r) r.Severidad = Severidad.Advertencia).
                                          Select(Function(r) r.Mensaje).ToList()
            Dim textoAdvertencias As String = Nothing
            If advertencias.Count > 0 Then
                Dim p = String.Join(vbCrLf, advertencias) & vbCrLf & vbCrLf & "¿Continuar de todos modos?"
                If MessageBox.Show(p, "Advertencia", MessageBoxButtons.YesNo,
                                   MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
                textoAdvertencias = String.Join(" | ", advertencias)
            End If

            ' 2) Confirmación final
            Dim conf = $"Traspasar {kilos:N2} kg netos" & vbCrLf &
                       $"DESDE el bin #{idOrigen}  HACIA el bin #{idDestino}." & vbCrLf & vbCrLf &
                       "¿Confirmar?"
            If MessageBox.Show(conf, "Confirmar traspaso", MessageBoxButtons.YesNo,
                               MessageBoxIcon.Question) <> DialogResult.Yes Then Return

            ' 3) Ejecución
            ServicioMovimientos.Trasvasar(idOrigen, idDestino, kilos, UsuarioActualId, textoAdvertencias)

            AgregarLog(_bin.Id, "Traspaso", $"{kilos:N2} kg · bin #{idOrigen} → bin #{idDestino}")
            txtKilos.Clear()
            RecargarBin()
            If _otro IsNot Nothing Then
                Dim r = RepositorioBins.ObtenerResumen(_otro.Id)
                If r IsNot Nothing Then
                    _otro = r
                    MostrarOtro()
                End If
            End If
            CargarUbicaciones()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' 3. UBICACIÓN
    ' =================================================================
    Private Sub btnUbicar_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing Then Return
        If cmbUbicacion.SelectedValue Is Nothing Then
            Aviso("Seleccione una cámara.")
            Return
        End If

        Dim idUbicacion = Convert.ToInt32(cmbUbicacion.SelectedValue)
        Dim nombre = cmbUbicacion.Text

        If MessageBox.Show($"¿Mover el bin #{_bin.Id} a {nombre}?", "Confirmar ubicación",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

        Try
            ServicioMovimientos.CambiarUbicacion(_bin.Id, idUbicacion, UsuarioActualId)
            AgregarLog(_bin.Id, "Ubicación", $"Movido a {nombre}")
            RecargarBin()
            CargarUbicaciones()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' UTILIDADES
    ' =================================================================
    Private Sub AgregarLog(idBin As Integer, accion As String, detalle As String)
        dgvLog.Rows.Insert(0, DateTime.Now.ToString("HH:mm:ss"), idBin, accion, detalle)
    End Sub

    ' Acepta "12.5" y "12,5" por igual
    Private Function LeerDecimal(texto As String, ByRef valor As Decimal) As Boolean
        Return Decimal.TryParse(texto.Trim().Replace(",", "."), NumberStyles.Number,
                                CultureInfo.InvariantCulture, valor)
    End Function

    Private Sub Aviso(texto As String)
        MessageBox.Show(texto, "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
    End Sub

    Private Sub ErrorMsg(ex As Exception)
        MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Class
