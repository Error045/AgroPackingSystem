Imports MySql.Data.MySqlClient

' Existencia de pallets en cámaras (pestaña "Pallets" de Totales).
' Un pallet está en cámara cuando su ubicación es de frío (funciones_id 5) o
' de maduración (funciones_id 7) y su estado es "Ingreso Cámara Frío" (6) o
' "Ingreso Cámara Maduración" (14), igual que lo asigna ucUbicacionPallets.
Public Class ucReportePallets

    Private Const FILTRO_EN_CAMARA As String =
        "p.estado = 1 " &
        "AND p.estados_contenedores_id IN (6, 14) " &
        "AND tu.funciones_id IN (5, 7) "

    Private _cargando As Boolean = False

    Private Sub ucReportePallets_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Me.DesignMode Then Return

        ConfigurarEstiloGrid(dgvCamaras)
        ConfigurarEstiloGrid(dgvPallets)
        CargarDatos()
    End Sub

    ' Recarga todo manteniendo la cámara seleccionada
    Public Sub CargarDatos()
        Dim idSeleccionado As Integer = IdCamaraSeleccionada()

        CargarResumenCamaras()
        CargarComboCamaras(idSeleccionado)
        ActualizarDetalle(IdCamaraSeleccionada())
    End Sub

    Private Function IdCamaraSeleccionada() As Integer
        If cmbCamaras.SelectedValue IsNot Nothing AndAlso IsNumeric(cmbCamaras.SelectedValue) Then
            Return Convert.ToInt32(cmbCamaras.SelectedValue)
        End If
        Return 0
    End Function

    ' ---------------------------------------------------------------
    ' Resumen: una fila por cámara (también las vacías)
    ' ---------------------------------------------------------------
    Private Sub CargarResumenCamaras()
        Dim sql As String =
            "SELECT tu.id AS id_ubicacion, tu.nombre AS Camara, " &
            "       CASE tu.funciones_id WHEN 5 THEN 'Frío' WHEN 7 THEN 'Maduración' END AS Tipo, " &
            "       COUNT(p.id) AS Pallets, " &
            "       IFNULL(SUM(p.numero_cajas), 0) AS Cajas, " &
            "       IFNULL(SUM(p.kilos_netos), 0) AS Kilos_Netos, " &
            "       IFNULL(SUM(p.kilos_brutos), 0) AS Kilos_Brutos, " &
            "       MIN(p.fecha_registro) AS Ingreso_Mas_Antiguo " &
            "FROM tipos_ubicaciones tu " &
            "LEFT JOIN pallets p ON p.tipos_ubicaciones_id = tu.id " &
            "      AND p.estado = 1 AND p.estados_contenedores_id IN (6, 14) " &
            "WHERE tu.estado = 1 AND tu.funciones_id IN (5, 7) " &
            "GROUP BY tu.id, tu.nombre, tu.funciones_id " &
            "ORDER BY tu.nombre"

        Dim dt As DataTable = ObtenerDatos(sql)
        dgvCamaras.DataSource = dt

        If dgvCamaras.Columns.Count > 0 Then
            dgvCamaras.Columns("id_ubicacion").Visible = False
            dgvCamaras.Columns("Camara").HeaderText = "CÁMARA"
            dgvCamaras.Columns("Tipo").HeaderText = "TIPO"
            dgvCamaras.Columns("Pallets").HeaderText = "PALLETS"
            dgvCamaras.Columns("Cajas").HeaderText = "CAJAS"
            dgvCamaras.Columns("Kilos_Netos").HeaderText = "KILOS NETOS"
            dgvCamaras.Columns("Kilos_Brutos").HeaderText = "KILOS BRUTOS"
            dgvCamaras.Columns("Ingreso_Mas_Antiguo").HeaderText = "INGRESO MÁS ANTIGUO"

            FormatoNumerico(dgvCamaras, "Pallets", "N0")
            FormatoNumerico(dgvCamaras, "Cajas", "N0")
            FormatoNumerico(dgvCamaras, "Kilos_Netos", "N1")
            FormatoNumerico(dgvCamaras, "Kilos_Brutos", "N1")
            dgvCamaras.Columns("Ingreso_Mas_Antiguo").DefaultCellStyle.Format = "dd-MM-yyyy HH:mm"
        End If

        ' Totales generales (todas las cámaras)
        Dim totPallets As Integer = 0, totCajas As Integer = 0
        Dim totKilos As Double = 0
        For Each r As DataRow In dt.Rows
            totPallets += Convert.ToInt32(r("Pallets"))
            totCajas += Convert.ToInt32(r("Cajas"))
            totKilos += Convert.ToDouble(r("Kilos_Netos"))
        Next
        lblTotales.Text = String.Format("Total en cámaras: {0:N0} pallets  |  {1:N0} cajas  |  {2:N1} kg netos",
                                        totPallets, totCajas, totKilos)
    End Sub

    Private Sub CargarComboCamaras(idSeleccionar As Integer)
        Dim sql As String =
            "SELECT id, nombre FROM tipos_ubicaciones " &
            "WHERE estado = 1 AND funciones_id IN (5, 7) ORDER BY nombre"
        Dim dt As DataTable = ObtenerDatos(sql)

        Dim fila As DataRow = dt.NewRow()
        fila("id") = 0
        fila("nombre") = "--- TODAS LAS CÁMARAS ---"
        dt.Rows.InsertAt(fila, 0)

        _cargando = True
        Try
            cmbCamaras.DataSource = dt
            cmbCamaras.DisplayMember = "nombre"
            cmbCamaras.ValueMember = "id"
            cmbCamaras.SelectedValue = idSeleccionar
            If cmbCamaras.SelectedIndex < 0 Then cmbCamaras.SelectedIndex = 0
        Finally
            _cargando = False
        End Try
    End Sub

    ' ---------------------------------------------------------------
    ' Detalle: un registro por pallet en cámara
    ' ---------------------------------------------------------------
    Public Sub ActualizarDetalle(idUbicacion As Integer)
        Dim sql As String =
            "SELECT p.id AS id_pallet, tu.nombre AS Camara, " &
            "       CASE tu.funciones_id WHEN 5 THEN 'Frío' WHEN 7 THEN 'Maduración' END AS Tipo, " &
            "       IFNULL(cx.Producto, '') AS Producto, " &
            "       IFNULL(cx.Variedad, '') AS Variedad, " &
            "       IFNULL(cx.Calibre, '') AS Calibre, " &
            "       p.numero_cajas AS Cajas, p.kilos_netos AS Kilos_Netos, p.kilos_brutos AS Kilos_Brutos, " &
            "       p.fecha_registro AS Fecha_Ingreso, " &
            "       ROUND(TIMESTAMPDIFF(MINUTE, p.fecha_registro, NOW()) / 1440, 1) AS Dias_En_Camara " &
            "FROM pallets p " &
            "JOIN tipos_ubicaciones tu ON tu.id = p.tipos_ubicaciones_id " &
            "LEFT JOIN ( " &
            "    SELECT c.pallet_id, " &
            "           GROUP_CONCAT(DISTINCT pr.nombre ORDER BY pr.nombre SEPARATOR ', ') AS Producto, " &
            "           GROUP_CONCAT(DISTINCT v.nombre ORDER BY v.nombre SEPARATOR ', ') AS Variedad, " &
            "           GROUP_CONCAT(DISTINCT cal.nombre ORDER BY cal.id SEPARATOR ', ') AS Calibre " &
            "    FROM cajas c " &
            "    JOIN productos pr ON pr.id = c.productos_id " &
            "    JOIN variedades v ON v.id = c.variedades_id " &
            "    JOIN calibres cal ON cal.id = c.calibres_id " &
            "    WHERE c.estado = 1 " &
            "    GROUP BY c.pallet_id " &
            ") cx ON cx.pallet_id = p.id " &
            "WHERE " & FILTRO_EN_CAMARA

        Dim parametros As MySqlParameter() = Nothing
        If idUbicacion > 0 Then
            sql &= "AND p.tipos_ubicaciones_id = @id "
            parametros = {New MySqlParameter("@id", idUbicacion)}
        End If
        sql &= "ORDER BY tu.nombre, p.fecha_registro, p.id"

        Dim dt As DataTable = ObtenerDatos(sql, parametros)
        dgvPallets.DataSource = dt

        If dgvPallets.Columns.Count > 0 Then
            dgvPallets.Columns("id_pallet").HeaderText = "N° PALLET"
            dgvPallets.Columns("Camara").HeaderText = "CÁMARA"
            dgvPallets.Columns("Tipo").HeaderText = "TIPO"
            dgvPallets.Columns("Producto").HeaderText = "PRODUCTO"
            dgvPallets.Columns("Variedad").HeaderText = "VARIEDAD"
            dgvPallets.Columns("Calibre").HeaderText = "CALIBRE"
            dgvPallets.Columns("Cajas").HeaderText = "CAJAS"
            dgvPallets.Columns("Kilos_Netos").HeaderText = "KILOS NETOS"
            dgvPallets.Columns("Kilos_Brutos").HeaderText = "KILOS BRUTOS"
            dgvPallets.Columns("Fecha_Ingreso").HeaderText = "INGRESO"
            dgvPallets.Columns("Dias_En_Camara").HeaderText = "DÍAS EN CÁMARA"

            dgvPallets.Columns("id_pallet").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            FormatoNumerico(dgvPallets, "Cajas", "N0")
            FormatoNumerico(dgvPallets, "Kilos_Netos", "N1")
            FormatoNumerico(dgvPallets, "Kilos_Brutos", "N1")
            FormatoNumerico(dgvPallets, "Dias_En_Camara", "N1")
            dgvPallets.Columns("Fecha_Ingreso").DefaultCellStyle.Format = "dd-MM-yyyy HH:mm"
        End If

        ' Totales de lo que se está viendo
        Dim cajas As Integer = 0
        Dim kilos As Double = 0
        For Each r As DataRow In dt.Rows
            If Not IsDBNull(r("Cajas")) Then cajas += Convert.ToInt32(r("Cajas"))
            If Not IsDBNull(r("Kilos_Netos")) Then kilos += Convert.ToDouble(r("Kilos_Netos"))
        Next
        lblVista.Text = String.Format("En vista: {0:N0} pallets  |  {1:N0} cajas  |  {2:N1} kg netos",
                                      dt.Rows.Count, cajas, kilos)
    End Sub

    ' ---------------------------------------------------------------
    ' Eventos
    ' ---------------------------------------------------------------
    Private Sub cmbCamaras_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbCamaras.SelectedIndexChanged
        If _cargando Then Return
        ActualizarDetalle(IdCamaraSeleccionada())
    End Sub

    ' Clic en una cámara del resumen: filtra el detalle por esa cámara
    Private Sub dgvCamaras_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvCamaras.CellClick
        If e.RowIndex < 0 Then Return
        Dim valor As Object = dgvCamaras.Rows(e.RowIndex).Cells("id_ubicacion").Value
        If valor Is Nothing OrElse IsDBNull(valor) Then Return
        cmbCamaras.SelectedValue = Convert.ToInt32(valor) ' dispara SelectedIndexChanged
    End Sub

    Private Sub btnActualizar_Click(sender As Object, e As EventArgs) Handles btnActualizar.Click
        CargarDatos()
    End Sub

    ' Resalta los pallets con más días en cámara
    Private Sub dgvPallets_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles dgvPallets.CellFormatting
        If e.RowIndex < 0 OrElse dgvPallets.Columns(e.ColumnIndex).Name <> "Dias_En_Camara" Then Return
        If e.Value Is Nothing OrElse IsDBNull(e.Value) Then Return

        Dim dias As Double = Convert.ToDouble(e.Value)
        Dim fila As DataGridViewRow = dgvPallets.Rows(e.RowIndex)
        If dias > 15 Then
            fila.DefaultCellStyle.BackColor = Color.FromArgb(255, 205, 210)
            fila.DefaultCellStyle.ForeColor = Color.FromArgb(183, 28, 28)
        ElseIf dias > 7 Then
            fila.DefaultCellStyle.BackColor = Color.FromArgb(255, 249, 196)
            fila.DefaultCellStyle.ForeColor = Color.FromArgb(130, 119, 23)
        Else
            fila.DefaultCellStyle.BackColor = Color.White
            fila.DefaultCellStyle.ForeColor = Color.Black
        End If
    End Sub

    ' ---------------------------------------------------------------
    ' Estilo
    ' ---------------------------------------------------------------
    Private Shared Sub FormatoNumerico(dgv As DataGridView, columna As String, formato As String)
        dgv.Columns(columna).DefaultCellStyle.Format = formato
        dgv.Columns(columna).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
    End Sub

    Private Shared Sub ConfigurarEstiloGrid(dgv As DataGridView)
        With dgv
            .BackgroundColor = Color.White
            .BorderStyle = BorderStyle.None
            .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            .ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None

            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 66, 91)
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 12, FontStyle.Bold)
            .ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            .ColumnHeadersHeight = 35
            .EnableHeadersVisualStyles = False

            .RowTemplate.Height = 30
            .DefaultCellStyle.Font = New Font("Segoe UI", 10)
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
            .ReadOnly = True
            .AllowUserToAddRows = False
            .AllowUserToDeleteRows = False
            .RowHeadersVisible = False
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        End With
    End Sub

End Class
