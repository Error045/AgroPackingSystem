Imports System.Drawing
Imports System.Globalization
Imports System.Linq
Imports System.Windows.Forms

' =====================================================================
' PANTALLA "REPESAJE Y TRASPASO DE BINS"
' Se construye por código: NO necesita diseñador ni archivo .Designer.vb.
'
' FLUJO DE TRABAJO (ej.: dejar varios bins con un neto parejo)
'  A. Bin que entrega / recibe: se escanea, se pesa una vez (repesaje) y
'     se deja a un costado. Su neto se va actualizando solo con cada traspaso.
'  B. Bin en la pesa, uno tras otro:
'     1. "Registrar peso inicial": repesa el bin con la lectura de la pesa.
'     2. Se agrega o saca fruta (del bin A) mirando la pesa.
'     3. "Confirmar traspaso": vuelve a leer la pesa. La diferencia con el
'        peso inicial es lo que se traspasó:
'           sube  -> el bin B recibió esos kilos del bin A
'           baja  -> el bin B entregó esos kilos al bin A
'  Si el bin A llega a 0 queda "Vacío" y se puede escanear otro.
'  Al final, el bin A se puede repesar para ver si cuadra.
'  El objetivo de neto es solo una ayuda visual (opcional, sin tolerancia fija).
'  También sirve solo para cambiar un bin de cámara, sin pesarlo.
'
'  GUÍA DE DESPACHO (opcional): si se elige un borrador arriba, cada bin B
'  que confirma su traspaso entra solo a esa guía, para no tener que volver
'  a escanearlo cuando ya está apilado. Un bin que no necesitó ajuste se
'  agrega con "Asignar bin B a la guía". Un bin que queda vacío sale solo de
'  su borrador.
' =====================================================================
Public Class ucBinActivo
    Inherits UserControl

    ' --- Estado ---
    Private _fuente As ResumenBin            ' A: bin que entrega / recibe
    Private _bin As ResumenBin               ' B: bin en la pesa
    Private _lecturaInicial As Decimal?      ' bruto leído en el paso 1 (Nothing = aún no)

    ' --- Controles: cabecera ---
    Private lblBascula As Label
    Private txtObjetivo As TextBox

    ' --- Controles: A ---
    Private txtCodigoFuente As TextBox
    Private lblFuenteTitulo As Label
    Private lblFuenteKilos As Label
    Private btnRepesarFuente As Button
    Private btnQuitarFuente As Button

    ' --- Controles: B ---
    Private txtCodigo As TextBox
    Private lblTitulo As Label
    Private lblDetalle As Label
    Private lblKilos As Label
    Private btnPesoInicial As Button
    Private lblEnVivo As Label
    Private lblObjetivo As Label
    Private btnConfirmar As Button
    Private cmbUbicacion As ComboBox
    Private btnUbicar As Button

    ' --- Controles: guía de despacho (borrador al que se van asignando los bins) ---
    Private cmbGuia As ComboBox
    Private lblGuia As Label
    Private btnAsignarGuia As Button

    Private dgvLog As DataGridView
    Private WithEvents tmrBascula As System.Windows.Forms.Timer

    Private Shared ReadOnly FuenteNormal As New Font("Segoe UI", 12)
    Private Shared ReadOnly FuenteBoton As New Font("Segoe UI", 13, FontStyle.Bold)
    Private Shared ReadOnly FuenteGrande As New Font("Segoe UI", 16, FontStyle.Bold)

    ' =================================================================
    ' CONSTRUCCIÓN DE LA INTERFAZ
    ' =================================================================
    Public Sub New()
        MyBase.New()
        ConstruirUI()
    End Sub

    Private Function Etiqueta(padre As Control, texto As String, x As Integer, y As Integer,
                              Optional fuente As Font = Nothing) As Label
        Dim l As New Label With {.Text = texto, .Location = New Point(x, y), .AutoSize = True,
                                 .Font = If(fuente, FuenteNormal)}
        padre.Controls.Add(l)
        Return l
    End Function

    Private Function Caja(padre As Control, x As Integer, y As Integer, ancho As Integer) As TextBox
        Dim t As New TextBox With {.Location = New Point(x, y), .Width = ancho,
                                   .Font = New Font("Segoe UI", 16)}
        padre.Controls.Add(t)
        Return t
    End Function

    Private Function Boton(padre As Control, texto As String, x As Integer, y As Integer,
                           ancho As Integer, alto As Integer, alClick As EventHandler,
                           Optional color As Color = Nothing) As Button
        Dim b As New Button With {.Text = texto, .Location = New Point(x, y), .Size = New Size(ancho, alto),
                                  .Font = FuenteBoton, .FlatStyle = FlatStyle.Flat}
        If color <> Nothing Then
            b.BackColor = color
            b.ForeColor = Color.White
        End If
        AddHandler b.Click, alClick
        padre.Controls.Add(b)
        Return b
    End Function

    Private Sub ConstruirUI()
        Me.Font = FuenteNormal

        Dim raiz As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4}
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 70))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 64))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 520))
        raiz.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.Controls.Add(raiz)

        ' ---------- Cabecera: báscula y objetivo ----------
        Dim pnlTop As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(30, 45, 60)}
        lblBascula = New Label With {.Location = New Point(15, 12), .AutoSize = True, .ForeColor = Color.White,
                                     .Font = New Font("Segoe UI", 24, FontStyle.Bold), .Text = "PESA: --- kg"}
        pnlTop.Controls.Add(lblBascula)
        Dim lObj = Etiqueta(pnlTop, "Neto objetivo (opcional):", 520, 22)
        lObj.ForeColor = Color.White
        txtObjetivo = Caja(pnlTop, 740, 14, 120)
        Etiqueta(pnlTop, "kg", 865, 22).ForeColor = Color.White
        raiz.Controls.Add(pnlTop, 0, 0)

        ' ---------- Guía de despacho: los bins terminados se agregan solos ----------
        Dim pnlGuia As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(225, 240, 225)}
        Etiqueta(pnlGuia, "Asignar a guía (borrador):", 15, 20)
        cmbGuia = New ComboBox With {.Location = New Point(235, 15), .Width = 420, .Font = FuenteNormal,
                                     .DropDownStyle = ComboBoxStyle.DropDownList}
        AddHandler cmbGuia.SelectionChangeCommitted, Sub(s, e) MostrarGuia()
        pnlGuia.Controls.Add(cmbGuia)
        Boton(pnlGuia, "↻", 665, 10, 50, 42, Sub(s, e) CargarGuias())
        btnAsignarGuia = Boton(pnlGuia, "Asignar bin B a la guía", 725, 8, 260, 46,
                               Sub(s, e) AsignarAGuia(_bin, True), Color.SeaGreen)
        lblGuia = New Label With {.Location = New Point(995, 10), .Size = New Size(380, 46), .Font = FuenteNormal}
        pnlGuia.Controls.Add(lblGuia)
        raiz.Controls.Add(pnlGuia, 0, 1)

        ' ---------- Zona de trabajo: A | B ----------
        Dim trabajo As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1}
        trabajo.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 40))
        trabajo.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 60))

        ' A. Bin que entrega / recibe
        Dim gbA As New GroupBox With {.Text = "A. Bin que entrega / recibe", .Dock = DockStyle.Fill,
                                      .Font = FuenteBoton, .BackColor = Color.FromArgb(255, 248, 230)}
        Etiqueta(gbA, "Código:", 15, 40)
        txtCodigoFuente = Caja(gbA, 95, 32, 160)
        AddHandler txtCodigoFuente.KeyDown, Sub(s, e) If e.KeyCode = Keys.Enter Then e.SuppressKeyPress = True : CargarFuente()
        Boton(gbA, "Cargar", 265, 30, 110, 42, Sub(s, e) CargarFuente())
        lblFuenteTitulo = New Label With {.Location = New Point(15, 90), .Size = New Size(420, 60), .Font = FuenteNormal,
                                          .Text = "Escanee el bin del que se sacará (o al que se devolverá) fruta."}
        lblFuenteKilos = New Label With {.Location = New Point(15, 155), .AutoSize = True, .Font = FuenteGrande}
        gbA.Controls.AddRange(New Control() {lblFuenteTitulo, lblFuenteKilos})
        btnRepesarFuente = Boton(gbA, "Repesar este bin (en la pesa)", 15, 210, 360, 60,
                                 AddressOf btnRepesarFuente_Click, Color.DarkOrange)
        Etiqueta(gbA, "Úselo al empezar y al final, para ver si cuadra.", 15, 275).ForeColor = Color.DimGray
        btnQuitarFuente = Boton(gbA, "Cambiar de bin", 15, 320, 200, 50, Sub(s, e) QuitarFuente())
        trabajo.Controls.Add(gbA, 0, 0)

        ' B. Bin en la pesa
        Dim gbB As New GroupBox With {.Text = "B. Bin en la pesa", .Dock = DockStyle.Fill, .Font = FuenteBoton}
        Etiqueta(gbB, "Código:", 15, 40)
        txtCodigo = Caja(gbB, 95, 32, 160)
        AddHandler txtCodigo.KeyDown, Sub(s, e) If e.KeyCode = Keys.Enter Then e.SuppressKeyPress = True : BuscarBin()
        Boton(gbB, "Cargar", 265, 30, 110, 42, Sub(s, e) BuscarBin())
        lblTitulo = New Label With {.Location = New Point(15, 85), .AutoSize = True, .Font = FuenteGrande,
                                    .Text = "Escanee el bin que está en la pesa"}
        lblDetalle = New Label With {.Location = New Point(15, 120), .AutoSize = True, .Font = FuenteNormal}
        lblKilos = New Label With {.Location = New Point(15, 145), .AutoSize = True,
                                   .Font = New Font("Segoe UI", 12, FontStyle.Bold)}
        gbB.Controls.AddRange(New Control() {lblTitulo, lblDetalle, lblKilos})

        btnPesoInicial = Boton(gbB, "1. Registrar peso inicial", 15, 185, 330, 60,
                               AddressOf btnPesoInicial_Click, Color.SteelBlue)
        btnConfirmar = Boton(gbB, "2. Confirmar traspaso", 360, 185, 330, 60,
                             AddressOf btnConfirmar_Click, Color.ForestGreen)
        lblEnVivo = New Label With {.Location = New Point(15, 255), .Size = New Size(740, 70), .Font = FuenteGrande}
        lblObjetivo = New Label With {.Location = New Point(15, 330), .Size = New Size(740, 30), .Font = FuenteNormal,
                                      .ForeColor = Color.DarkSlateBlue}
        gbB.Controls.AddRange(New Control() {lblEnVivo, lblObjetivo})

        Etiqueta(gbB, "Mover a cámara:", 15, 395)
        cmbUbicacion = New ComboBox With {.Location = New Point(160, 390), .Width = 330, .Font = FuenteNormal,
                                          .DropDownStyle = ComboBoxStyle.DropDownList}
        gbB.Controls.Add(cmbUbicacion)
        btnUbicar = Boton(gbB, "Mover", 500, 385, 140, 45, AddressOf btnUbicar_Click)
        Etiqueta(gbB, "(no requiere pesar)", 15, 435).ForeColor = Color.DimGray
        trabajo.Controls.Add(gbB, 1, 0)

        raiz.Controls.Add(trabajo, 0, 2)

        ' ---------- Registro de la sesión ----------
        dgvLog = New DataGridView With {
            .Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False, .RowHeadersVisible = False,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .BackgroundColor = Color.White, .Font = FuenteNormal
        }
        dgvLog.Columns.Add("hora", "Hora")
        dgvLog.Columns.Add("bin", "Bin")
        dgvLog.Columns.Add("accion", "Acción")
        dgvLog.Columns.Add("detalle", "Detalle")
        dgvLog.Columns("hora").FillWeight = 10
        dgvLog.Columns("bin").FillWeight = 8
        dgvLog.Columns("accion").FillWeight = 18
        dgvLog.Columns("detalle").FillWeight = 64
        raiz.Controls.Add(dgvLog, 0, 3)

        tmrBascula = New System.Windows.Forms.Timer With {.Interval = 400}
        ActualizarBotones()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing AndAlso tmrBascula IsNot Nothing Then tmrBascula.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    ' =================================================================
    ' CARGA INICIAL Y PESA
    ' =================================================================
    Private Sub ucBinActivo_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Me.DesignMode Then Return
        CargarUbicaciones()
        CargarGuias()
        tmrBascula.Start()
        txtCodigoFuente.Focus()
    End Sub

    Private Sub tmrBascula_Tick(sender As Object, e As EventArgs) Handles tmrBascula.Tick
        Try
            lblBascula.Text = $"PESA: {PesoBascula():N2} kg"
        Catch
            lblBascula.Text = "PESA: sin lectura"
        End Try
        ActualizarEnVivo()
    End Sub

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
            cmbUbicacion.SelectedIndex = -1   ' sin cámara elegida: evita mover por error
        Catch ex As Exception
            MessageBox.Show("Error al cargar ubicaciones: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ActualizarBotones()
        btnRepesarFuente.Enabled = _fuente IsNot Nothing
        btnQuitarFuente.Enabled = _fuente IsNot Nothing
        btnPesoInicial.Enabled = _bin IsNot Nothing
        btnConfirmar.Enabled = _bin IsNot Nothing AndAlso _fuente IsNot Nothing AndAlso _lecturaInicial.HasValue
        btnUbicar.Enabled = _bin IsNot Nothing
        If btnAsignarGuia IsNot Nothing Then btnAsignarGuia.Enabled = _bin IsNot Nothing AndAlso GuiaSeleccionada() > 0
    End Sub

    ' Muestra en vivo cuánto ha cambiado la pesa desde el peso inicial
    ' y, si hay objetivo, cuánto falta o sobra.
    Private Sub ActualizarEnVivo()
        If _bin Is Nothing Then
            lblEnVivo.Text = ""
            lblObjetivo.Text = ""
            Return
        End If

        Dim peso As Decimal
        Try
            peso = PesoBascula()
        Catch
            Return
        End Try

        If _lecturaInicial.HasValue Then
            Dim dif = peso - _lecturaInicial.Value
            Dim sentido As String
            If dif > 0.005D Then
                sentido = $"→ RECIBE {dif:N2} kg" & If(_fuente IsNot Nothing, $" del bin #{_fuente.Id}", "")
                lblEnVivo.ForeColor = Color.ForestGreen
            ElseIf dif < -0.005D Then
                sentido = $"→ ENTREGA {-dif:N2} kg" & If(_fuente IsNot Nothing, $" al bin #{_fuente.Id}", "")
                lblEnVivo.ForeColor = Color.Firebrick
            Else
                sentido = "→ sin cambio"
                lblEnVivo.ForeColor = Color.DimGray
            End If
            lblEnVivo.Text = $"Inicial {_lecturaInicial.Value:N2}  ·  Ahora {peso:N2}  ·  Neto {peso - _bin.Tara:N2} kg" &
                             vbCrLf & sentido
        Else
            lblEnVivo.ForeColor = Color.DimGray
            lblEnVivo.Text = "Ponga el bin en la pesa y pulse ""1. Registrar peso inicial""."
        End If

        Dim objetivo As Decimal
        If LeerDecimal(txtObjetivo.Text, objetivo) AndAlso objetivo > 0 Then
            Dim brutoObjetivo = objetivo + _bin.Tara
            Dim falta = brutoObjetivo - peso
            Dim txt = $"Para {objetivo:N2} kg netos la pesa debe marcar {brutoObjetivo:N2} kg (tara {_bin.Tara:N2})"
            If falta > 0.005D Then
                txt &= $"  ·  faltan {falta:N2} kg"
            ElseIf falta < -0.005D Then
                txt &= $"  ·  sobran {-falta:N2} kg"
            Else
                txt &= "  ·  ✔ en el objetivo"
            End If
            lblObjetivo.Text = txt
        Else
            lblObjetivo.Text = ""
        End If
    End Sub

    ' =================================================================
    ' A. BIN QUE ENTREGA / RECIBE
    ' =================================================================
    Private Sub CargarFuente()
        Dim id As Integer
        If Not Integer.TryParse(txtCodigoFuente.Text.Trim(), id) Then
            Aviso("El código no es válido.")
            Return
        End If
        If _bin IsNot Nothing AndAlso _bin.Id = id Then
            Aviso("Ese bin es el que está en la pesa (B). El bin A debe ser otro.")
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
            If r.EstadoId = EstadoDespachado Then
                Aviso($"El bin {id} figura como despachado (Salida de Packing).")
                Return
            End If
            _fuente = r
            MostrarFuente()
            ActualizarBotones()
            txtCodigo.Focus()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub MostrarFuente()
        If _fuente Is Nothing Then
            lblFuenteTitulo.Text = "Escanee el bin del que se sacará (o al que se devolverá) fruta."
            lblFuenteKilos.Text = ""
            Return
        End If
        lblFuenteTitulo.Text = $"BIN #{_fuente.Id} · {_fuente.Producto} {_fuente.Variedad}" & vbCrLf &
                               $"Calibre {_fuente.Calibre} · {_fuente.Ubicacion} · {_fuente.Estado}"
        lblFuenteKilos.Text = $"Neto {_fuente.Neto:N2} kg  (bruto {_fuente.Bruto:N2})"
        lblFuenteKilos.ForeColor = If(_fuente.Neto <= 0.01D, Color.Firebrick, Color.Black)
    End Sub

    Private Sub RecargarFuente()
        If _fuente Is Nothing Then Return
        Dim r = RepositorioBins.ObtenerResumen(_fuente.Id)
        If r IsNot Nothing Then _fuente = r
        MostrarFuente()
    End Sub

    Private Sub QuitarFuente()
        _fuente = Nothing
        txtCodigoFuente.Clear()
        MostrarFuente()
        ActualizarBotones()
        txtCodigoFuente.Focus()
    End Sub

    Private Sub btnRepesarFuente_Click(sender As Object, e As EventArgs)
        If _fuente Is Nothing Then Return
        Dim bruto = PesoBascula()
        If bruto <= 0 Then
            Aviso("La pesa no marca peso. Ponga el bin A en la pesa.")
            Return
        End If
        Dim netoNuevo = bruto - _fuente.Tara
        Dim dif = netoNuevo - _fuente.Neto
        If MessageBox.Show($"Bin #{_fuente.Id} (A)" & vbCrLf &
                           $"Neto según el sistema: {_fuente.Neto:N2} kg" & vbCrLf &
                           $"Neto en la pesa: {netoNuevo:N2} kg" & vbCrLf &
                           $"Diferencia: {dif:+0.00;-0.00;0.00} kg" & vbCrLf & vbCrLf &
                           "¿Registrar el repesaje?", "Repesar bin A",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            ServicioMovimientos.Repesar(_fuente.Id, bruto, UsuarioActualId)
            AgregarLog(_fuente.Id, "Repesaje (A)", $"Neto {netoNuevo:N2} kg · diferencia {dif:+0.00;-0.00;0.00} kg")
            RecargarFuente()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' B. BIN EN LA PESA
    ' =================================================================
    Private Sub BuscarBin()
        Dim id As Integer
        If Not Integer.TryParse(txtCodigo.Text.Trim(), id) Then
            Aviso("El código no es válido.")
            Return
        End If
        If _fuente IsNot Nothing AndAlso _fuente.Id = id Then
            Aviso("Ese bin es el bin A (entrega / recibe). En la pesa debe ir otro.")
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
            If r.EstadoId = EstadoDespachado Then
                Aviso($"El bin {id} figura como despachado (Salida de Packing).")
                Return
            End If

            _bin = r
            _lecturaInicial = Nothing
            MostrarBin()
            ActualizarBotones()
            ActualizarEnVivo()
            txtCodigo.SelectAll()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    Private Sub MostrarBin()
        If _bin Is Nothing Then
            lblTitulo.Text = "Escanee el bin que está en la pesa"
            lblDetalle.Text = ""
            lblKilos.Text = ""
            Return
        End If
        lblTitulo.Text = $"BIN #{_bin.Id}  ·  {_bin.Producto} {_bin.Variedad}"
        Dim det = $"Calibre {_bin.Calibre}  ·  {_bin.Ubicacion}  ·  {_bin.Estado}"
        Try
            Dim enGuia = ServicioGuias.BorradorDeBin(_bin.Id)
            If enGuia > 0 Then det &= $"  ·  en borrador #{enGuia}"
        Catch
        End Try
        If _fuente IsNot Nothing AndAlso _fuente.CalibreId <> _bin.CalibreId Then det &= "   ⚠ calibre distinto al bin A"
        lblDetalle.Text = det
        lblDetalle.ForeColor = If(det.Contains("⚠"), Color.Firebrick, Color.Black)
        lblKilos.Text = $"Sistema: bruto {_bin.Bruto:N2}  |  tara {_bin.Tara:N2}  |  neto {_bin.Neto:N2} kg"
    End Sub

    Private Sub RecargarBin()
        If _bin Is Nothing Then Return
        Dim r = RepositorioBins.ObtenerResumen(_bin.Id)
        If r IsNot Nothing Then _bin = r
        MostrarBin()
    End Sub

    Private Sub LimpiarBin()
        _bin = Nothing
        _lecturaInicial = Nothing
        txtCodigo.Clear()
        MostrarBin()
        ActualizarBotones()
        ActualizarEnVivo()
        txtCodigo.Focus()
    End Sub

    ' PASO 1: repesa el bin con la lectura actual y la guarda como punto de partida
    Private Sub btnPesoInicial_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing Then Return
        Dim bruto = PesoBascula()
        If bruto <= 0 Then
            Aviso("La pesa no marca peso.")
            Return
        End If

        Try
            If _bin.Neto > 0 Then
                Dim netoNuevo = bruto - _bin.Tara
                Dim dif = netoNuevo - _bin.Neto
                ServicioMovimientos.Repesar(_bin.Id, bruto, UsuarioActualId)
                AgregarLog(_bin.Id, "Repesaje", $"Neto {netoNuevo:N2} kg · diferencia {dif:+0.00;-0.00;0.00} kg")
            Else
                ' Bin vacío: no hay nada que repesar, solo se toma la lectura como base
                AgregarLog(_bin.Id, "Peso inicial", $"Bin vacío · pesa {bruto:N2} kg")
            End If
            _lecturaInicial = bruto
            RecargarBin()
            ActualizarBotones()
            ActualizarEnVivo()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' PASO 2: la diferencia entre la pesa ahora y el peso inicial es el traspaso
    Private Sub btnConfirmar_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing OrElse Not _lecturaInicial.HasValue Then Return
        If _fuente Is Nothing Then
            Aviso("Cargue primero el bin A (el que entrega o recibe fruta).")
            Return
        End If

        Dim ahora = PesoBascula()
        Dim dif = Math.Round(ahora - _lecturaInicial.Value, 2)
        If Math.Abs(dif) < 0.01D Then
            Aviso("La pesa marca lo mismo que el peso inicial: no hubo traspaso.")
            Return
        End If

        Dim kilos = Math.Abs(dif)
        Dim idOrigen = If(dif > 0, _fuente.Id, _bin.Id)
        Dim idDestino = If(dif > 0, _bin.Id, _fuente.Id)
        Dim texto = If(dif > 0,
                       $"El bin #{_bin.Id} RECIBE {kilos:N2} kg del bin #{_fuente.Id}.",
                       $"El bin #{_bin.Id} ENTREGA {kilos:N2} kg al bin #{_fuente.Id}.")

        Try
            Dim resultados = ServicioMovimientos.Previsualizar(idOrigen, idDestino, kilos)
            Dim bloqueos = resultados.Where(Function(r) r.Severidad = Severidad.Bloqueo).Select(Function(r) r.Mensaje).ToList()
            If bloqueos.Count > 0 Then
                Dim extra = ""
                If dif > 0 AndAlso kilos > _fuente.Neto Then
                    extra = vbCrLf & vbCrLf & "Si el bin A todavía tiene fruta, repéselo para corregir su neto."
                End If
                MessageBox.Show(String.Join(vbCrLf, bloqueos) & extra, "No se puede realizar el traspaso",
                                MessageBoxButtons.OK, MessageBoxIcon.Stop)
                Return
            End If
            Dim advertencias = resultados.Where(Function(r) r.Severidad = Severidad.Advertencia).Select(Function(r) r.Mensaje).ToList()

            Dim pregunta = texto & vbCrLf & $"(pesa: {_lecturaInicial.Value:N2} → {ahora:N2} kg)"
            If advertencias.Count > 0 Then pregunta &= vbCrLf & vbCrLf & "⚠ " & String.Join(vbCrLf & "⚠ ", advertencias)
            If MessageBox.Show(pregunta & vbCrLf & vbCrLf & "¿Confirmar?", "Confirmar traspaso",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

            ServicioMovimientos.Trasvasar(idOrigen, idDestino, kilos, UsuarioActualId,
                                          If(advertencias.Count > 0, String.Join(" | ", advertencias), Nothing))

            RecargarBin()
            RecargarFuente()
            AgregarLog(_bin.Id, If(dif > 0, "Recibe", "Entrega"),
                       $"{kilos:N2} kg {If(dif > 0, "desde", "hacia")} bin #{_fuente.Id} · queda neto {_bin.Neto:N2} kg · " &
                       $"bin A queda {_fuente.Neto:N2} kg")

            ' Guía: el bin B terminado entra al borrador; un bin que quedó vacío sale de su borrador
            QuitarDeGuiaSiVacio(_fuente)
            QuitarDeGuiaSiVacio(_bin)
            AsignarAGuia(_bin, False)

            If _fuente.Neto <= 0.01D Then
                AgregarLog(_fuente.Id, "Bin A vacío", "Pasó a estado Vacío")
                Aviso($"El bin #{_fuente.Id} (A) quedó vacío." & vbCrLf & "Escanee otro bin A para seguir.")
                QuitarFuente()
            End If

            LimpiarBin()   ' listo para el siguiente bin
            If _fuente Is Nothing Then txtCodigoFuente.Focus()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' UBICACIÓN (solo cambia de cámara, sin pesar)
    ' =================================================================
    Private Sub btnUbicar_Click(sender As Object, e As EventArgs)
        If _bin Is Nothing Then Return
        If cmbUbicacion.SelectedValue Is Nothing Then
            Aviso("Seleccione una cámara.")
            Return
        End If

        Dim idUbicacion = Convert.ToInt32(cmbUbicacion.SelectedValue)
        Dim nombre = cmbUbicacion.Text

        ' Si la cámara está llena se avisa (y esa pregunta reemplaza a la confirmación normal)
        Dim llena As String = Nothing
        Try
            llena = OcupacionUbicaciones.AvisoCapacidad(New Dictionary(Of Integer, Integer) From {{idUbicacion, 1}})
        Catch
        End Try
        ' A la Salida: el bin queda como "Salida de Packing" (17), igual que despachado
        Dim fila = TryCast(cmbUbicacion.SelectedItem, DataRowView)
        Dim esSalida = fila IsNot Nothing AndAlso Convert.ToInt32(fila("funciones_id")) = FuncionSalida
        Dim avisoSalida = If(esSalida,
            "⚠ El bin quedará como SALIDA DE PACKING (fuera del inventario)." & vbCrLf &
            "Si sale con guía de despacho, use la pantalla Guía Despacho: un bin que ya está en la Salida " &
            "no se podrá agregar después a una guía." & vbCrLf & vbCrLf, "")

        Dim pregunta = If(llena IsNot Nothing, llena & vbCrLf & vbCrLf, "") & avisoSalida & $"¿Mover el bin #{_bin.Id} a {nombre}?"
        Dim advertir = llena IsNot Nothing OrElse esSalida
        If MessageBox.Show(pregunta, If(esSalida, "Salida de Packing", If(llena IsNot Nothing, "Cámara llena", "Confirmar ubicación")),
                           MessageBoxButtons.YesNo,
                           If(advertir, MessageBoxIcon.Warning, MessageBoxIcon.Question),
                           If(advertir, MessageBoxDefaultButton.Button2, MessageBoxDefaultButton.Button1)) <> DialogResult.Yes Then Return

        Try
            ServicioMovimientos.CambiarUbicacion(_bin.Id, idUbicacion, UsuarioActualId)
            AgregarLog(_bin.Id, "Ubicación", $"Movido a {nombre}" & If(esSalida, " · estado Salida de Packing", ""))
            CargarUbicaciones()
            If esSalida Then
                LimpiarBin()   ' ya no está en inventario
            Else
                RecargarBin()
            End If
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

    ' =================================================================
    ' GUÍA DE DESPACHO: con un borrador elegido, cada bin B que termina
    ' su traspaso se agrega solo a la guía (sin volver a escanearlo).
    ' Los borradores se crean en la pantalla "Guía Despacho".
    ' =================================================================
    Private Sub CargarGuias()
        Dim anterior = GuiaSeleccionada()
        Try
            Dim dt = ServicioGuias.ListarBorradores()
            Dim fila = dt.NewRow()
            fila("id") = 0
            fila("texto") = "(no asignar a guía)"
            dt.Rows.InsertAt(fila, 0)
            cmbGuia.DataSource = Nothing
            cmbGuia.DisplayMember = "texto"
            cmbGuia.ValueMember = "id"
            cmbGuia.DataSource = dt
            cmbGuia.SelectedIndex = 0
            For i = 0 To dt.Rows.Count - 1
                If Convert.ToInt32(dt.Rows(i)("id")) = anterior Then cmbGuia.SelectedIndex = i
            Next
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
        MostrarGuia()
    End Sub

    Private Function GuiaSeleccionada() As Integer
        If cmbGuia Is Nothing OrElse cmbGuia.SelectedValue Is Nothing OrElse IsDBNull(cmbGuia.SelectedValue) Then Return 0
        Return Convert.ToInt32(cmbGuia.SelectedValue)
    End Function

    Private Sub MostrarGuia()
        Dim id = GuiaSeleccionada()
        If id = 0 Then
            lblGuia.Text = "Los bins no se asignan a ninguna guía."
            lblGuia.ForeColor = Color.DimGray
        Else
            Try
                Dim kilos As Decimal
                Dim n = ServicioGuias.TotalesBorrador(id, kilos)
                lblGuia.Text = $"En la guía: {n} {If(n = 1, "bin", "bins")} · {kilos:N2} kg netos" & vbCrLf &
                               "Cada bin B confirmado se agrega solo."
                lblGuia.ForeColor = Color.DarkGreen
            Catch ex As Exception
                lblGuia.Text = "No se pudo leer la guía."
                lblGuia.ForeColor = Color.Firebrick
            End Try
        End If
        ActualizarBotones()
    End Sub

    ' Agrega el bin al borrador elegido. "manual" = lo pidió el operador con el botón.
    ' Si no se puede (reglas de la guía), avisa, pero lo ya pesado queda guardado.
    Private Sub AsignarAGuia(bin As ResumenBin, manual As Boolean)
        Dim guiaId = GuiaSeleccionada()
        If bin Is Nothing OrElse guiaId = 0 Then Return
        If bin.Neto <= 0.01D Then
            If manual Then Aviso($"El bin #{bin.Id} no tiene fruta: no se puede agregar a la guía.")
            Return
        End If
        Try
            Dim actual = ServicioGuias.BorradorDeBin(bin.Id)
            If actual = guiaId Then
                If manual Then Aviso($"El bin #{bin.Id} ya está en esta guía.")
                Return
            End If
            If actual > 0 Then
                Aviso($"El bin #{bin.Id} ya está en el borrador #{actual}: no se agregó a esta guía.")
                Return
            End If
            Dim advertencias = ServicioGuias.AgregarBin(guiaId, bin.Id, UsuarioActualId)
            Dim detalle = $"Agregado al borrador #{guiaId} · neto {bin.Neto:N2} kg"
            If advertencias.Count > 0 Then detalle &= " · ⚠ " & String.Join(" | ", advertencias.Select(Function(a) a.Mensaje))
            AgregarLog(bin.Id, "Guía", detalle)
        Catch ex As Exception
            AgregarLog(bin.Id, "Guía: NO agregado", ex.Message)
            MessageBox.Show($"El bin #{bin.Id} no se pudo agregar a la guía:" & vbCrLf & vbCrLf & ex.Message &
                            If(manual, "", vbCrLf & vbCrLf & "El traspaso sí quedó guardado."),
                            "Guía de despacho", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
        MostrarGuia()
    End Sub

    ' Un bin que quedó sin fruta no puede salir en una guía: se saca de su borrador
    Private Sub QuitarDeGuiaSiVacio(bin As ResumenBin)
        If bin Is Nothing OrElse bin.Neto > 0.01D Then Return
        Try
            Dim guiaId = ServicioGuias.BorradorDeBin(bin.Id)
            If guiaId = 0 Then Return
            ServicioGuias.QuitarBin(guiaId, bin.Id)
            AgregarLog(bin.Id, "Guía", $"Quitado del borrador #{guiaId} (quedó sin fruta)")
            MostrarGuia()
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
