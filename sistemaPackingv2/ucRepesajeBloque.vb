Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

' =====================================================================
' PANTALLA "REPESAJE EN BLOQUE" (se construye por código, sin diseñador)
'
'  1. Con el lector se leen los códigos de los bines, de abajo hacia arriba (hasta 3).
'     Cuántos se leen define cuántos se pesan. Sirve cualquier bin en stock: no necesita
'     orden ni cambio de estado previo.
'  2. Se pesan en el mismo orden en que se leyeron. La primera captura cierra la lectura.
'  3. El transporte levanta los bines de a uno: el bruto de cada uno es la diferencia con lo
'     que ya marcaba la pesa. El contenedor (y su tara) es el que el bin tiene registrado.
'  4. Lo que perdió cada bin queda como merma por deshidratación.
'  5. Al guardar se registran todos juntos y, si hay una guía elegida, entran a
'     ese borrador. La guía se emite desde "Guía Despacho".
' =====================================================================
Public Class ucRepesajeBloque
    Inherits UserControl

    Private Const MaxBines As Integer = 3
    Private Const LecturasPromedio As Integer = 10         ' 10 lecturas cada 100 ms = 1 segundo
    Private Const ToleranciaEstable As Decimal = 5D        ' kg de variación permitidos en ese segundo
    Private Const PorcentajeAviso As Decimal = 10D         ' variación que pide revisar antes de guardar

    ' Bin escaneado: datos para mostrar + datos para guardar
    Private Class Fila
        Public Property Bin As ResumenBin
        Public Property Item As RepesajeItem
    End Class

    Private ReadOnly _filas As New List(Of Fila)
    Private ReadOnly _lecturas As New List(Of Decimal)
    Private _pesaAnterior As Decimal = 0D                  ' lo que marcaba la pesa en la última captura

    Private raiz As TableLayoutPanel
    Private lblPesa As Label
    Private lblTotal As Label
    Private lblEstable As Label
    Private cmbGuia As ComboBox
    Private lblGuia As Label
    Private txtCodigo As TextBox
    Private btnAgregar As Button
    Private lblPaso As Label
    Private dgv As DataGridView
    Private btnCapturar As Button
    Private btnGuardar As Button
    Private btnSoloGuia As Button
    Private btnQuitar As Button
    Private btnRepetir As Button
    Private btnLimpiar As Button
    Private lblResultado As Label
    Private ReadOnly _timer As New System.Windows.Forms.Timer With {.Interval = 100}

    Private Shared ReadOnly FuenteNormal As New Font("Segoe UI", 12)
    Private Shared ReadOnly FuenteBoton As New Font("Segoe UI", 13, FontStyle.Bold)

    ' =================================================================
    ' INTERFAZ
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

    Private Function Boton(padre As Control, texto As String, x As Integer, y As Integer, ancho As Integer,
                           alto As Integer, color As Color, accion As Action) As Button
        Dim b As New Button With {.Text = texto, .Location = New Point(x, y), .Size = New Size(ancho, alto),
                                  .Font = FuenteBoton, .FlatStyle = FlatStyle.Flat, .BackColor = color,
                                  .ForeColor = If(color = Color.White, Color.Black, Color.White)}
        AddHandler b.Click, Sub(s, e) accion()
        padre.Controls.Add(b)
        Return b
    End Function

    Private Sub ConstruirUI()
        Me.Font = FuenteNormal
        raiz = New TableLayoutPanel With {.ColumnCount = 1, .RowCount = 6}
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 80))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 90))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 110))
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 194))     ' justo para 3 bines: los botones quedan siempre a la vista
        raiz.RowStyles.Add(New RowStyle(SizeType.Absolute, 150))
        raiz.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.Controls.Add(raiz)

        ' ---------- Pesa ----------
        Dim pnlPesa As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(30, 45, 60)}
        lblPesa = Etiqueta(pnlPesa, "ESTE BIN: --- kg", 15, 14, New Font("Segoe UI", 26, FontStyle.Bold))
        lblPesa.ForeColor = Color.White
        lblTotal = Etiqueta(pnlPesa, "", 520, 12, FuenteBoton)
        lblTotal.ForeColor = Color.White
        lblEstable = Etiqueta(pnlPesa, "", 520, 42, FuenteBoton)
        raiz.Controls.Add(pnlPesa, 0, 0)

        ' ---------- Guía ----------
        Dim pnlGuia As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.FromArgb(225, 240, 225)}
        Etiqueta(pnlGuia, "Asignar a guía (opcional):", 15, 18)
        cmbGuia = New ComboBox With {.Location = New Point(235, 14), .Width = 420, .Font = FuenteNormal,
                                     .DropDownStyle = ComboBoxStyle.DropDownList}
        AddHandler cmbGuia.SelectionChangeCommitted, Sub(s, e) AlCambiarGuia()
        pnlGuia.Controls.Add(cmbGuia)
        Boton(pnlGuia, "↻", 665, 9, 50, 42, Color.White, Sub() CargarGuias(GuiaSeleccionada()))
        Boton(pnlGuia, "Nueva guía…", 725, 9, 170, 42, Color.SeaGreen, AddressOf NuevaGuia)
        lblGuia = Etiqueta(pnlGuia, "", 235, 56)
        raiz.Controls.Add(pnlGuia, 0, 1)

        ' ---------- Lectura de códigos ----------
        Dim pnlScan As New Panel With {.Dock = DockStyle.Fill}
        Etiqueta(pnlScan, "Código del bin:", 15, 24)
        txtCodigo = New TextBox With {.Location = New Point(150, 16), .Width = 190, .Font = New Font("Segoe UI", 16)}
        AddHandler txtCodigo.KeyDown, Sub(s, e)
                                          If e.KeyCode <> Keys.Enter Then Return
                                          e.SuppressKeyPress = True
                                          AgregarBin()
                                      End Sub
        pnlScan.Controls.Add(txtCodigo)
        btnAgregar = Boton(pnlScan, "Agregar", 350, 12, 135, 46, Color.SteelBlue, AddressOf AgregarBin)
        lblPaso = Etiqueta(pnlScan, "", 15, 72, FuenteBoton)
        lblPaso.ForeColor = Color.DarkSlateBlue
        raiz.Controls.Add(pnlScan, 0, 2)

        ' ---------- Bines ----------
        dgv = New DataGridView With {
            .Dock = DockStyle.Fill, .ReadOnly = True, .AllowUserToAddRows = False, .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False, .RowHeadersVisible = False, .MultiSelect = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect, .BackgroundColor = Color.White,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, .Font = FuenteNormal
        }
        dgv.RowTemplate.Height = 44
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        dgv.ColumnHeadersHeight = 50
        For Each c In {"Bin", "Producto", "Calibre", "Ubicación", "Contenedor", "Bruto anterior", "Bruto nuevo", "Neto anterior", "Neto nuevo", "Merma kg", "Merma %"}
            dgv.Columns.Add(c, c)
            dgv.Columns(c).SortMode = DataGridViewColumnSortMode.NotSortable
        Next
        For Each c In {"Bruto anterior", "Bruto nuevo", "Neto anterior", "Neto nuevo", "Merma kg", "Merma %"}
            dgv.Columns(c).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        Next
        dgv.Columns("Bin").FillWeight = 65
        dgv.Columns("Calibre").FillWeight = 75
        dgv.Columns("Contenedor").FillWeight = 135
        dgv.Columns("Merma %").FillWeight = 85
        raiz.Controls.Add(dgv, 0, 3)

        ' ---------- Acciones ----------
        Dim pnlFin As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.WhiteSmoke}
        btnCapturar = Boton(pnlFin, "Capturar peso", 15, 10, 180, 66, Color.SteelBlue, AddressOf Capturar)
        btnGuardar = Boton(pnlFin, "Guardar repesaje", 205, 10, 200, 66, Color.ForestGreen, AddressOf Guardar)
        btnSoloGuia = Boton(pnlFin, "A la guía sin repesar", 415, 10, 220, 66, Color.DarkOrange, AddressOf SoloGuia)
        btnQuitar = Boton(pnlFin, "Quitar bin", 645, 10, 120, 66, Color.White, AddressOf QuitarBin)
        btnLimpiar = Boton(pnlFin, "Limpiar", 775, 10, 100, 66, Color.White, AddressOf Limpiar)
        btnRepetir = Boton(pnlFin, "Volver a pesar", 885, 10, 160, 66, Color.White, AddressOf VolverAPesar)
        lblResultado = New Label With {.Location = New Point(15, 84), .Size = New Size(970, 60), .Font = FuenteNormal,
                                       .ForeColor = Color.SeaGreen}
        pnlFin.Controls.Add(lblResultado)
        raiz.Controls.Add(pnlFin, 0, 4)

        AddHandler _timer.Tick, AddressOf LeerPesa
        Refrescar()
    End Sub

    ' El panel central de Form1 tiene tamaño fijo y puede ser más grande que la pantalla:
    ' se usa solo la parte que se ve, para no cortar columnas ni botones.
    Private Sub AjustarAVisible(sender As Object, e As EventArgs) Handles MyBase.Load, MyBase.Resize
        If raiz Is Nothing Then Return
        Dim visible = Me.ClientSize
        Dim f = Me.FindForm()
        If f IsNot Nothing Then
            Dim inicio = f.PointToClient(Me.PointToScreen(Point.Empty))
            visible = New Size(Math.Min(visible.Width, f.ClientSize.Width - inicio.X),
                               Math.Min(visible.Height, f.ClientSize.Height - inicio.Y))
        End If
        raiz.Size = visible
    End Sub

    Private Sub ucRepesajeBloque_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Me.DesignMode Then Return
        CargarGuias(0)
        _timer.Start()
        Me.BeginInvoke(New Action(AddressOf Enfocar))   ' lista para el lector sin tocar la pantalla
    End Sub

    ' Form1 a veces quita la pantalla sin hacerle Dispose: el temporizador se detiene igual
    Protected Overrides Sub OnParentChanged(e As EventArgs)
        MyBase.OnParentChanged(e)
        If Me.Parent Is Nothing Then _timer.Stop()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then _timer.Dispose()
        MyBase.Dispose(disposing)
    End Sub

    ' =================================================================
    ' PESA
    ' =================================================================
    Private Sub LeerPesa(sender As Object, e As EventArgs)
        Dim valor = BasculaManager.Instancia.PesoActual
        If Double.IsNaN(valor) OrElse Double.IsInfinity(valor) Then Return
        _lecturas.Add(Convert.ToDecimal(valor))
        If _lecturas.Count > LecturasPromedio Then _lecturas.RemoveAt(0)

        MostrarPeso()
        If PesoPromedio() <= 0 Then
            lblEstable.Text = ""
        ElseIf PesaEstable() Then
            lblEstable.Text = "● Estable"
            lblEstable.ForeColor = Color.LightGreen
        Else
            lblEstable.Text = "● Moviéndose…"
            lblEstable.ForeColor = Color.Orange
        End If
    End Sub

    ' Grande: el peso del bin que toca. Más chico: el total y lo que se le resta por cada bin ya pesado
    Private Sub MostrarPeso()
        Dim total = PesoPromedio()
        Dim sig = Siguiente()
        If sig IsNot Nothing Then
            lblPesa.Text = $"BIN {sig.Bin.Id}: {Math.Max(0D, total - _pesaAnterior):N1} kg"
        ElseIf _filas.Count > 0 Then
            lblPesa.Text = "PESAJE COMPLETO"
        Else
            lblPesa.Text = $"PESA: {total:N1} kg"
        End If
        lblTotal.Text = $"Total báscula: {total:N1}" &
                        String.Concat(_filas.Where(Function(f) f.Item.NetoNuevo.HasValue).
                                      Select(Function(f) $"  −  bin {f.Bin.Id}: {f.Item.NetoNuevo.Value + f.Bin.Tara:N1}"))
    End Sub

    Private Function PesoPromedio() As Decimal
        If _lecturas.Count = 0 Then Return 0D
        Return Math.Round(_lecturas.Average(), 1)
    End Function

    Private Function PesaEstable() As Boolean
        Return _lecturas.Count = LecturasPromedio AndAlso _lecturas.Max() - _lecturas.Min() <= ToleranciaEstable
    End Function

    ' =================================================================
    ' BINES DEL TRANSPORTE
    ' =================================================================
    ' El lector termina cada código con Enter. Leídos todos, el foco va a la grilla para que
    ' una lectura de más no presione ningún botón.
    Private Sub Enfocar()
        If txtCodigo.Enabled Then txtCodigo.Focus() Else dgv.Focus()
    End Sub

    Private Sub AgregarBin()
        Dim id As Integer
        If Not Integer.TryParse(txtCodigo.Text.Trim(), id) Then
            Aviso("El código del bin no es válido.")
            txtCodigo.SelectAll()
            Return
        End If
        txtCodigo.Clear()
        If _filas.Any(Function(f) f.Bin.Id = id) Then
            Aviso($"El bin {id} ya está en la lista.")
            Return
        End If
        If Not LecturaAbierta() Then Return

        Try
            Dim bin = RepositorioBins.ObtenerResumen(id)
            If bin Is Nothing Then
                Aviso($"El bin {id} no existe.")
                Return
            End If
            Dim motivo = ServicioMovimientos.MotivoNoRepesable(bin.Activo, bin.EstadoId, bin.Neto)
            If motivo <> "" Then
                Aviso($"El bin {id} no se puede repesar: {motivo}.")
                Return
            End If
            _filas.Add(New Fila With {
                .Bin = bin,
                .Item = New RepesajeItem With {.BinId = bin.Id, .Tara = bin.Tara, .Capacidad = bin.Capacidad,
                                                .NetoAnterior = bin.Neto}})
            lblResultado.Text = ""
            Refrescar()
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
        Enfocar()
    End Sub

    ' Quitar un bin ya pesado obliga a pesar de nuevo: cambia la carga del transporte
    Private Sub QuitarBin()
        If dgv.CurrentRow Is Nothing Then Return
        Dim fila = _filas(dgv.CurrentRow.Index)
        If fila.Item.NetoNuevo.HasValue AndAlso
           MessageBox.Show($"El bin {fila.Bin.Id} ya está pesado. Si lo quita hay que volver a pesar los demás desde cero." & vbCrLf & "¿Quitarlo?",
                           "Quitar bin", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        If fila.Item.NetoNuevo.HasValue Then DescartarPesos()
        _filas.Remove(fila)
        Refrescar()
        Enfocar()
    End Sub

    Private Sub VolverAPesar()
        DescartarPesos()
        Refrescar()
        Enfocar()
    End Sub

    Private Sub Limpiar()
        _filas.Clear()
        DescartarPesos()
        Refrescar()
        Enfocar()
    End Sub

    ' Vuelve a empezar el pesaje: el transporte baja todo y levanta desde el primer bin
    Private Sub DescartarPesos()
        For Each f In _filas
            f.Item.NetoNuevo = Nothing
        Next
        _pesaAnterior = 0D
    End Sub

    ' Primer bin de la lista que falta pesar (Nothing = todos pesados)
    Private Function Siguiente() As Fila
        Return _filas.FirstOrDefault(Function(f) Not f.Item.NetoNuevo.HasValue)
    End Function

    ' Se leen códigos hasta llegar a 3 o hasta capturar el primer peso
    Private Function LecturaAbierta() As Boolean
        Return _filas.Count < MaxBines AndAlso Not _filas.Any(Function(f) f.Item.NetoNuevo.HasValue)
    End Function

    Private Function PesoCapturado() As Boolean
        Return _filas.Count > 0 AndAlso _filas.All(Function(f) f.Item.NetoNuevo.HasValue)
    End Function

    Private Sub Refrescar()
        dgv.Rows.Clear()
        For Each f In _filas
            Dim b = f.Bin
            Dim brutoNuevo = "", netoNuevo = "", merma = "", porcentaje = ""
            If f.Item.NetoNuevo.HasValue Then
                Dim kg = b.Neto - f.Item.NetoNuevo.Value       ' positivo = perdió peso
                brutoNuevo = (f.Item.NetoNuevo.Value + b.Tara).ToString("N2")
                netoNuevo = f.Item.NetoNuevo.Value.ToString("N2")
                merma = kg.ToString("N2")
                porcentaje = (kg / b.Neto * 100D).ToString("N1") & " %"
            End If
            dgv.Rows.Add(b.Id, $"{b.Producto} {b.Variedad}", b.Calibre, b.Ubicacion, $"{b.TipoContenedor} ({b.Tara:0.##} kg)",
                         b.Bruto.ToString("N2"), brutoNuevo, b.Neto.ToString("N2"), netoNuevo, merma, porcentaje)
        Next
        Dim sig = Siguiente()
        If sig IsNot Nothing Then dgv.CurrentCell = dgv.Rows(_filas.IndexOf(sig)).Cells(0)

        Dim abierta = LecturaAbierta()
        txtCodigo.Enabled = abierta
        btnAgregar.Enabled = abierta
        btnCapturar.Enabled = sig IsNot Nothing
        btnGuardar.Enabled = PesoCapturado()
        btnSoloGuia.Enabled = _filas.Count > 0 AndAlso GuiaSeleccionada() > 0
        btnQuitar.Enabled = _filas.Count > 0
        btnLimpiar.Enabled = _filas.Count > 0
        btnRepetir.Enabled = _filas.Any(Function(f) f.Item.NetoNuevo.HasValue)

        If _filas.Count = 0 Then
            lblPaso.Text = $"Lea los códigos con el lector, de abajo hacia arriba (hasta {MaxBines})."
        ElseIf sig Is Nothing Then
            lblPaso.Text = "Revise la merma y guarde."
        Else
            lblPaso.Text = If(abierta, $"{_filas.Count} leído(s). Lea el siguiente o, si no hay más, ", "") &
                           $"{If(abierta, "levante", "Levante")} el bin {sig.Bin.Id} ({_filas.IndexOf(sig) + 1} de {_filas.Count}) y capture."
        End If
    End Sub

    ' =================================================================
    ' CAPTURAR Y GUARDAR
    ' =================================================================
    Private Sub Capturar()
        Dim f = Siguiente()
        If f Is Nothing Then Return
        If PesoPromedio() <= 0 Then
            Aviso("La pesa no marca peso.")
            Return
        End If
        If Not PesaEstable() Then
            Aviso("La pesa todavía se está moviendo. Espere a que diga ""Estable"".")
            Return
        End If
        Try
            Dim ahora = PesoPromedio()
            ServicioMovimientos.PesarAcumulado(f.Item, ahora, _pesaAnterior)
            _pesaAnterior = ahora
            _lecturas.Clear()          ' el siguiente bin exige lecturas nuevas
        Catch ex As Exception
            Aviso(ex.Message)
        End Try
        Refrescar()
        Enfocar()
    End Sub

    Private Sub Guardar()
        If Not PesoCapturado() Then Return

        Dim anterior = _filas.Sum(Function(f) f.Item.NetoAnterior)
        Dim nuevo = _filas.Sum(Function(f) f.Item.NetoNuevo.Value)
        Dim merma = anterior - nuevo          ' positivo = perdió peso
        Dim textoMerma = If(merma >= 0, $"Merma por deshidratación: {merma:N2} kg ({merma / anterior * 100D:N1} %)",
                                        $"Aumento de peso: {-merma:N2} kg ({-merma / anterior * 100D:N1} %)")
        ' Se revisa bin por bin: en el total, un código cambiado podría compensarse con otro
        Dim raros = _filas.Where(Function(f) Math.Abs(f.Item.NetoNuevo.Value - f.Bin.Neto) > f.Bin.Neto * PorcentajeAviso / 100D).
                           Select(Function(f) f.Bin.Id).ToList()
        Dim guiaId = GuiaSeleccionada()

        Dim texto = $"Bines: {String.Join(", ", _filas.Select(Function(f) f.Bin.Id))}" & vbCrLf &
                    $"Neto anterior: {anterior:N2} kg" & vbCrLf &
                    $"Neto nuevo: {nuevo:N2} kg" & vbCrLf &
                    textoMerma & vbCrLf &
                    If(guiaId > 0, $"Guía: {cmbGuia.Text}", "Sin guía") & vbCrLf & vbCrLf
        Dim icono = MessageBoxIcon.Question
        If raros.Count > 0 Then
            texto &= $"⚠ Cambió más de {PorcentajeAviso:0} %: {String.Join(", ", raros)}. Revise que se hayan levantado en el orden en que se leyeron." & vbCrLf & vbCrLf
            icono = MessageBoxIcon.Warning
        End If
        If MessageBox.Show(texto & "¿Guardar el repesaje?", "Repesaje en bloque", MessageBoxButtons.YesNo, icono) <> DialogResult.Yes Then Return

        Dim ids = _filas.Select(Function(f) f.Bin.Id).ToList()
        Try
            ServicioMovimientos.RepesarBloque(_filas.Select(Function(f) f.Item).ToList(), UsuarioActualId)
        Catch ex As Exception
            ErrorMsg(ex)
            Return
        End Try

        ' El repesaje ya quedó guardado: un rechazo de la guía no lo deshace
        lblResultado.Text = $"✔ Repesados: {String.Join(", ", ids)}  ·  {textoMerma}"
        Limpiar()
        If guiaId > 0 Then AsignarAGuia(guiaId, ids, "El repesaje sí quedó guardado, pero estos bines no entraron a la guía:")
    End Sub

    ' =================================================================
    ' GUÍA DE DESPACHO
    ' =================================================================
    Private Sub SoloGuia()
        Dim guiaId = GuiaSeleccionada()
        If guiaId = 0 OrElse _filas.Count = 0 Then Return
        Dim ids = _filas.Select(Function(f) f.Bin.Id).ToList()
        If MessageBox.Show($"¿Agregar a la guía los bines {String.Join(", ", ids)} con sus kilos actuales, sin repesarlos?",
                           "Agregar a la guía", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        lblResultado.Text = ""
        Dim rechazados = AsignarAGuia(guiaId, ids, "Estos bines no entraron a la guía:")
        _filas.RemoveAll(Function(f) Not rechazados.Contains(f.Bin.Id))
        DescartarPesos()
        Refrescar()
    End Sub

    ' Agrega los bines al borrador uno por uno y devuelve los que no entraron
    Private Function AsignarAGuia(guiaId As Integer, ids As List(Of Integer), tituloRechazo As String) As List(Of Integer)
        Dim rechazados As New List(Of Integer)
        Dim motivos As New List(Of String)
        Dim avisos As New List(Of String)
        For Each id In ids
            Try
                If ServicioGuias.BorradorDeBin(id) = guiaId Then Continue For   ' ya estaba en esta guía
                avisos.AddRange(ServicioGuias.AgregarBin(guiaId, id, UsuarioActualId).Select(Function(a) a.Mensaje))
            Catch ex As Exception
                rechazados.Add(id)
                motivos.Add($"{id}: {ex.Message}")
            End Try
        Next

        Dim agregados = ids.Except(rechazados).ToList()
        If agregados.Count > 0 Then
            lblResultado.Text = (lblResultado.Text & vbCrLf & $"✔ En la guía: {String.Join(", ", agregados)}" &
                                 If(avisos.Count > 0, "  ⚠ " & String.Join(" | ", avisos), "")).Trim()
        End If
        MostrarGuia()
        If motivos.Count > 0 Then Aviso(tituloRechazo & vbCrLf & vbCrLf & String.Join(vbCrLf, motivos))
        Return rechazados
    End Function

    Private Function GuiaSeleccionada() As Integer
        If cmbGuia Is Nothing OrElse cmbGuia.SelectedValue Is Nothing Then Return 0
        Return Convert.ToInt32(cmbGuia.SelectedValue)
    End Function

    Private Sub CargarGuias(seleccionar As Integer)
        Try
            Dim dt = ServicioGuias.ListarBorradores()
            Dim ninguna = dt.NewRow()
            ninguna("id") = 0
            ninguna("texto") = "(sin guía)"
            dt.Rows.InsertAt(ninguna, 0)
            cmbGuia.DataSource = Nothing
            cmbGuia.DisplayMember = "texto"
            cmbGuia.ValueMember = "id"
            cmbGuia.DataSource = dt
            cmbGuia.SelectedValue = seleccionar
            If cmbGuia.SelectedIndex < 0 Then cmbGuia.SelectedIndex = 0   ' la guía ya no es borrador
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
        AlCambiarGuia()
    End Sub

    Private Sub AlCambiarGuia()
        MostrarGuia()
        btnSoloGuia.Enabled = _filas.Count > 0 AndAlso GuiaSeleccionada() > 0
        Enfocar()
    End Sub

    Private Sub MostrarGuia()
        Dim id = GuiaSeleccionada()
        If id = 0 Then
            lblGuia.Text = "Los bines se repesan sin asignarse a una guía."
            Return
        End If
        Try
            Dim kilos As Decimal
            Dim n = ServicioGuias.TotalesBorrador(id, kilos)
            lblGuia.Text = $"Lleva {n} bines · {kilos:N2} kg netos. Se emite desde ""Guía Despacho""."
        Catch ex As Exception
            lblGuia.Text = "No se pudo leer la guía: " & ex.Message
        End Try
    End Sub

    ' Crea un borrador con lo mínimo. Transportista, patente, etc. se completan en "Guía Despacho".
    Private Sub NuevaGuia()
        Try
            Dim tipos = ServicioGuias.ListarTiposSalida()
            Dim personas = ServicioGuias.ListarPersonas()
            Dim vacio = personas.NewRow()
            vacio("id") = 0
            vacio("nombre") = "(sin destinatario)"
            personas.Rows.InsertAt(vacio, 0)

            Using f As New Form With {.Text = "Nueva guía", .ClientSize = New Size(560, 230), .Font = FuenteNormal,
                                      .StartPosition = FormStartPosition.CenterParent, .MaximizeBox = False,
                                      .MinimizeBox = False, .FormBorderStyle = FormBorderStyle.FixedDialog}
                Etiqueta(f, "Tipo de salida:", 20, 28)
                Dim cmbTipo As New ComboBox With {.Location = New Point(160, 24), .Width = 380, .DropDownStyle = ComboBoxStyle.DropDownList,
                                                  .DisplayMember = "nombre", .ValueMember = "id", .DataSource = tipos}
                Etiqueta(f, "Destinatario:", 20, 83)
                Dim cmbPersona As New ComboBox With {.Location = New Point(160, 79), .Width = 380, .DropDownStyle = ComboBoxStyle.DropDownList,
                                                     .DisplayMember = "nombre", .ValueMember = "id", .DataSource = personas}
                f.Controls.Add(cmbTipo)
                f.Controls.Add(cmbPersona)
                Boton(f, "Crear guía", 160, 145, 180, 60, Color.SeaGreen, Sub() f.DialogResult = DialogResult.OK)
                Boton(f, "Cancelar", 360, 145, 180, 60, Color.White, Sub() f.DialogResult = DialogResult.Cancel)
                If f.ShowDialog(Me) <> DialogResult.OK OrElse cmbTipo.SelectedValue Is Nothing Then Return

                Dim id = ServicioGuias.GuardarCabecera(0, Convert.ToInt32(cmbTipo.SelectedValue),
                                                       Convert.ToInt32(cmbPersona.SelectedValue), Date.Today,
                                                       "", "", "", "", UsuarioActualId)
                CargarGuias(id)
            End Using
        Catch ex As Exception
            ErrorMsg(ex)
        End Try
    End Sub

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
