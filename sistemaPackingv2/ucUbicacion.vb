Imports System.Transactions
Imports MySql.Data.MySqlClient
'Imports System.Drawing 
Imports System.Drawing.Printing
Imports ZXing

Public Class ucUbicacion
    Inherits System.Windows.Forms.UserControl

    Private LoteTerminado As New List(Of Dictionary(Of String, String))
    Private dtUbicaciones As DataTable
    Private FilaActualImprimir As DataRow ' Variable global temporal para la impresión

    Public Event LoteGuardadoExitosamente()

    Private Sub ucUbicacion_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Not Me.DesignMode Then
            CargarUbicaciones()
            ConfigurarGridResumen()
        End If
    End Sub

    ' 1. Llenamos el ComboBox con las ubicaciones y su DISPONIBILIDAD
    Private Sub CargarUbicaciones()
        Try
            Dim sql As String =
                "SELECT u.id, " & OcupacionUbicaciones.ColumnaNombre("u", "c") & " AS DisplayName " &
                "FROM tipos_ubicaciones u " &
                "LEFT JOIN " & OcupacionUbicaciones.SubconsultaOcupados() & " c ON u.id = c.tipos_ubicaciones_id " &
                "WHERE u.estado = 1 AND u.funciones_id IN (5, 7)" ' Solo cámaras (frío y maduración): no patios, Basurero ni Salida

            dtUbicaciones = ObtenerDatos(sql) ' Asumo que tienes esta función global

            If dtUbicaciones IsNot Nothing AndAlso dtUbicaciones.Rows.Count > 0 Then
                cmbUbicacionGeneral.DataSource = dtUbicaciones
                cmbUbicacionGeneral.DisplayMember = "DisplayName"
                cmbUbicacionGeneral.ValueMember = "id"
            End If
        Catch ex As Exception
            MessageBox.Show("Error al cargar ubicaciones: " & ex.Message)
        End Try
    End Sub

    ' 2,5. Buscamos el Tipo de Contenedor y lo mostramos en la grilla
    Private Function ObtenerNombreContenedor(idContenedor As String) As String
        Dim nombreContenedor As String = "Desconocido"
        Dim query As String = "SELECT tara FROM tipos_contenedores WHERE id = @id"
        Using cmd = New MySqlCommand(query, ConexionBD.conexion)
            cmd.Parameters.AddWithValue("@id", idContenedor)
            Try
                ConexionBD.Abrir()
                Dim result = cmd.ExecuteScalar()
                If result IsNot Nothing AndAlso Not DBNull.Value.Equals(result) Then
                    nombreContenedor = result.ToString()
                End If
            Catch ex As Exception
                MessageBox.Show("Error al buscar el tipo de contenedor: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                ConexionBD.Cerrar()
            End Try
        End Using
        Return nombreContenedor
    End Function

    ' 2. Configuramos la grilla
    Private Sub ConfigurarGridResumen()
        dgvResumen.Columns.Clear()

        dgvResumen.Columns.Add("ID_CAL", "ID Ticket")
        dgvResumen.Columns.Add("Producto", "Producto")
        dgvResumen.Columns.Add("Variedad", "Variedad")
        dgvResumen.Columns.Add("Calibre", "Calibre")
        dgvResumen.Columns.Add("Bruto", "K. Brutos")
        dgvResumen.Columns.Add("Neto", "K. Netos")
        dgvResumen.Columns.Add("NombreContenedor", "Tipo Envase")

        Dim colTipoCont As New DataGridViewTextBoxColumn()
        colTipoCont.Name = "idTipoCont"
        colTipoCont.Visible = False
        dgvResumen.Columns.Add(colTipoCont)

        Dim colProceso As New DataGridViewTextBoxColumn()
        colProceso.Name = "idProceso"
        colProceso.Visible = False
        dgvResumen.Columns.Add(colProceso)

        Dim colUbicacion As New DataGridViewComboBoxColumn()
        colUbicacion.Name = "colUbicacion"
        colUbicacion.HeaderText = "Cámara Destino"
        If dtUbicaciones IsNot Nothing Then
            colUbicacion.DataSource = dtUbicaciones.Copy()
            colUbicacion.DisplayMember = "DisplayName"
            colUbicacion.ValueMember = "id"
        End If
        dgvResumen.Columns.Add(colUbicacion)

        dgvResumen.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        dgvResumen.AllowUserToAddRows = False
        dgvResumen.ReadOnly = False

        For Each col As DataGridViewColumn In dgvResumen.Columns
            If col.Name <> "colUbicacion" Then
                col.ReadOnly = True
                col.DefaultCellStyle.BackColor = Color.WhiteSmoke
            End If
        Next
    End Sub

    ' 3. Inyectar la lista de pesajes
    Public Sub RecibirDatosParaGuardar(datosLote As List(Of Dictionary(Of String, String)))
        LoteTerminado = datosLote
        dgvResumen.Rows.Clear()

        For Each item In LoteTerminado
            Dim rowIndex As Integer = dgvResumen.Rows.Add()
            Dim row As DataGridViewRow = dgvResumen.Rows(rowIndex)

            row.Cells("ID_CAL").Value = item("ID_CAL")
            row.Cells("Producto").Value = item("Producto")
            row.Cells("Variedad").Value = item("Variedad")
            row.Cells("Calibre").Value = item("Calibre")
            row.Cells("Bruto").Value = item("Bruto")
            row.Cells("Neto").Value = item("Neto")

            Dim idContenedor As String = item("idTipoCont")
            row.Cells("idTipoCont").Value = idContenedor
            row.Cells("idProceso").Value = If(item.ContainsKey("Proceso"), item("Proceso"), "0")
            row.Cells("NombreContenedor").Value = ObtenerNombreContenedor(idContenedor)
        Next
    End Sub

    Private Sub btnAplicarATodos_Click(sender As Object, e As EventArgs) Handles btnAplicarATodos.Click
        If cmbUbicacionGeneral.SelectedValue Is Nothing Then Return
        Dim idSeleccionado = cmbUbicacionGeneral.SelectedValue
        For Each row As DataGridViewRow In dgvResumen.Rows
            row.Cells("colUbicacion").Value = idSeleccionado
        Next
    End Sub

    ' 4. Guardado transaccional
    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        For Each row As DataGridViewRow In dgvResumen.Rows
            If row.Cells("colUbicacion").Value Is Nothing OrElse IsDBNull(row.Cells("colUbicacion").Value) Then
                MessageBox.Show("El ticket " & row.Cells("ID_CAL").Value.ToString() & " no tiene una cámara asignada.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
        Next

        ' Cámara llena: se avisa y el operario decide (ver OcupacionUbicaciones.vb)
        If Not OcupacionUbicaciones.ConfirmarCapacidad(OcupacionUbicaciones.ContarPorUbicacion(dgvResumen, "colUbicacion")) Then Return

        Dim idUsuario As Integer = 1
        Dim idFaseSistema As Integer = 4

        Dim sqlQuery As String =
            "UPDATE contenedores SET " &
            "   tipos_contenedores_id = @cont, kilos_brutos = @bruto, kilos_netos = @neto, " &
            "   tipos_ubicaciones_id = @ubicacionId, estados_contenedores_id = 6, ciclo = @ciclo, procesos_id = @proc, " &
            "   fecha_registro = NOW(), users_id_registro = @userId, updated_at = NOW() " &
            "WHERE id = @id; " &
            "INSERT INTO contenedores_historial (tipos_movimientos_id, tipos_contenedores_id, contenedores_id, tipos_ubicaciones_id, estados_contenedores_id, kilos_brutos, kilos_netos, ciclo, fecha_movimiento, users_id) " &
            "SELECT 1, tipos_contenedores_id, id, 4, 5, kilos_brutos, kilos_netos, @ciclo, NOW(), users_id_registro FROM contenedores WHERE id = @id; " &
            "INSERT INTO contenedores_historial (tipos_movimientos_id, tipos_contenedores_id, contenedores_id, tipos_ubicaciones_id, estados_contenedores_id, kilos_brutos, kilos_netos, ciclo, fecha_movimiento, users_id) " &
            "SELECT 2, tipos_contenedores_id, id, tipos_ubicaciones_id, 6, kilos_brutos, kilos_netos, @ciclo, NOW(), users_id_registro FROM contenedores WHERE id = @id;"

        Dim transaccion As MySqlTransaction = Nothing

        Try
            ConexionBD.Abrir()
            transaccion = ConexionBD.conexion.BeginTransaction()

            ' Calcular Ciclo
            Dim idRecepcion As Integer = 0
            Dim proximoCiclo As Integer = 1
            Dim primerIdContenedor As Integer = Convert.ToInt32(dgvResumen.Rows(0).Cells("ID_CAL").Value)

            Dim sqlRecep = "SELECT recepciones_id FROM contenedores WHERE id = @idCont LIMIT 1"
            Using cmdRecep = New MySqlCommand(sqlRecep, ConexionBD.conexion, transaccion)
                cmdRecep.Parameters.AddWithValue("@idCont", primerIdContenedor)
                idRecepcion = Convert.ToInt32(cmdRecep.ExecuteScalar())
            End Using

            Dim sqlCiclo = "SELECT COALESCE(MAX(ciclo), 0) + 1 FROM contenedores   WHERE recepciones_id = @idRec AND estados_contenedores_id NOT IN (1,2,3) "
            Using cmdMax = New MySqlCommand(sqlCiclo, ConexionBD.conexion, transaccion)
                cmdMax.Parameters.AddWithValue("@idRec", idRecepcion)
                proximoCiclo = Convert.ToInt32(cmdMax.ExecuteScalar())
            End Using

            Using cmd As New MySqlCommand(sqlQuery, ConexionBD.conexion, transaccion)
                cmd.Parameters.Add("@cont", MySqlDbType.Int32)
                cmd.Parameters.Add("@bruto", MySqlDbType.Double)
                cmd.Parameters.Add("@neto", MySqlDbType.Double)
                cmd.Parameters.Add("@ubicacionId", MySqlDbType.Int32)
                cmd.Parameters.Add("@ciclo", MySqlDbType.Int32)
                cmd.Parameters.Add("@userId", MySqlDbType.Int32)
                cmd.Parameters.Add("@id", MySqlDbType.Int32)
                cmd.Parameters.Add("@proc", MySqlDbType.Int32)

                For Each row As DataGridViewRow In dgvResumen.Rows
                    cmd.Parameters("@cont").Value = row.Cells("idTipoCont").Value
                    cmd.Parameters("@bruto").Value = row.Cells("Bruto").Value
                    cmd.Parameters("@neto").Value = row.Cells("Neto").Value
                    cmd.Parameters("@ubicacionId").Value = row.Cells("colUbicacion").Value
                    cmd.Parameters("@ciclo").Value = proximoCiclo
                    cmd.Parameters("@userId").Value = idUsuario
                    cmd.Parameters("@id").Value = row.Cells("ID_CAL").Value

                    Dim idProc As Integer = 0
                    Integer.TryParse(Convert.ToString(row.Cells("idProceso").Value), idProc)
                    cmd.Parameters("@proc").Value = If(idProc > 0, CObj(idProc), CObj(DBNull.Value))

                    cmd.ExecuteNonQuery()
                Next
            End Using

            For Each row As DataGridViewRow In dgvResumen.Rows
                Dim idProc As Integer = 0
                Integer.TryParse(Convert.ToString(row.Cells("idProceso").Value), idProc)
                RepositorioBins.CrearComposicionBinNuevo(Convert.ToInt32(row.Cells("ID_CAL").Value),
                                                         idProc, Convert.ToDecimal(row.Cells("Neto").Value),
                                                         transaccion)
            Next

            transaccion.Commit()
            MessageBox.Show("Los contenedores fueron ubicados correctamente. Procediendo a imprimir tickets...", "Proceso Terminado", MessageBoxButtons.OK, MessageBoxIcon.Information)

            CargarUbicaciones()

            ' 🟢 5. LLAMADA AL PROCESO DE IMPRESIÓN USANDO LA VISTA
            ImprimirTicketsLote()

            RaiseEvent LoteGuardadoExitosamente()

            ' 🟢 REGRESAR A ucCalibradoPesaje DIRECTAMENTE
            Dim panelPadre As Control = Me.Parent
            If panelPadre IsNot Nothing Then
                panelPadre.Controls.Clear()

                Dim ucCalibrado As New ucCalibradoPesaje()
                ucCalibrado.Dock = DockStyle.Fill
                panelPadre.Controls.Add(ucCalibrado)
            End If

        Catch ex As Exception
            If transaccion IsNot Nothing Then transaccion.Rollback()
            MessageBox.Show("Error al guardar. Se cancelaron los cambios." & vbCrLf & "Detalle: " & ex.Message, "Error BD", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            ConexionBD.Cerrar()
        End Try


    End Sub


    ' -------------------------------------------------------------------------
    ' SECCIÓN DE IMPRESIÓN
    ' -------------------------------------------------------------------------

    Private Sub ImprimirTicketsLote()
        Try
            For Each row As DataGridViewRow In dgvResumen.Rows
                Dim idContenedor As Integer = Convert.ToInt32(row.Cells("ID_CAL").Value)

                ' 🔥 CORRECCIÓN: Se inyecta el idContenedor directamente en la consulta
                Dim queryView As String =
                    "SELECT " &
                    "    a.id AS codigo, " &
                    "    a.recepciones_id AS recepcion, " &
                    "    j.tipo AS tipo, " &
                    "    k.id AS proceso, " &
                    "    h.nombre AS productor, " &
                    "    b.nombre AS producto, " &
                    "    c.nombre AS variedad, " &
                    "    d.tara AS tara, " &
                    "    a.kilos_brutos AS bruto, " &
                    "    a.kilos_netos AS neto, " &
                    "    a.ciclo AS ciclo, " &
                    "    g.prefijo AS prefijo, " &
                    "    i.nombre AS calibre, " &
                    "    i.numero AS numero, " &
                    "    l.nombre AS ubicacion, " &
                    "    a.fecha_registro AS fecha, " &
                    "    a.hora_registro AS hora, " &
                    "    f.nombre AS estado " &
                    "FROM contenedores a " &
                    "JOIN productos b ON a.productos_id = b.id " &
                    "JOIN variedades c ON a.variedades_id = c.id " &
                    "JOIN tipos_contenedores d ON a.tipos_contenedores_id = d.id " &
                    "JOIN recepciones e ON a.recepciones_id = e.id " &
                    "JOIN estados_contenedores f ON a.estados_contenedores_id = f.id " &
                    "LEFT JOIN fases_sistema g ON f.fases_sistema_id = g.id " &
                    "JOIN personas h ON e.personas_id = h.id " &
                    "JOIN calibres i ON a.calibres_id = i.id " &
                    "JOIN tipos_recepciones j ON e.tipos_recepciones_id = j.id " &
                    "LEFT JOIN procesos_recepciones pr ON e.id = pr.recepciones_id " &
                    "LEFT JOIN procesos k ON pr.procesos_id = k.id " &
                    "JOIN tipos_ubicaciones l ON a.tipos_ubicaciones_id = l.id " &
                    "WHERE a.id = " & idContenedor ' <--- EL PARÁMETRO AHORA SÍ PASA

                Dim dtTicket As DataTable = ObtenerDatos(queryView)

                If dtTicket IsNot Nothing AndAlso dtTicket.Rows.Count > 0 Then
                    FilaActualImprimir = dtTicket.Rows(0)

                    Using pd As New PrintDocument()
                        pd.DefaultPageSettings.PaperSize = New Printing.PaperSize("100x150", 394, 590)
                        pd.DefaultPageSettings.Margins = New Printing.Margins(0, 0, 0, 0)

                        ' OJO: Si tu impresora térmica NO está configurada como predeterminada en Windows, 
                        ' DEBES descomentar la siguiente línea y poner su nombre exacto.
                        ' pd.PrinterSettings.PrinterName = "ZDesigner GC420t" 

                        AddHandler pd.PrintPage, AddressOf PrintDocument_PrintPage
                        pd.Print()
                    End Using
                Else
                    MessageBox.Show("No se encontró la información cruzada para imprimir el ticket: " & idContenedor, "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Next
        Catch ex As Exception
            MessageBox.Show("Error al intentar imprimir: " & ex.Message, "Error de Impresión", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub PrintDocument_PrintPage(sender As Object, e As PrintPageEventArgs)
        ' Pasamos el DataRow actual a tu función de diseño
        DisenoTicket100x200(e, FilaActualImprimir)
    End Sub


    ' --- DISEÑO DEL TICKET (FUENTE SQL + PROCESO CON MEDIDAS CORRECTAS) ---
    Private Sub DisenoTicket100x200(e As PrintPageEventArgs, row As DataRow)
        Dim anchoPapel As Integer = 394
        Dim x As Integer = 20
        Dim y As Integer = 20

        ' 1. USAMOS LAS MISMAS FUENTES DEL CÓDIGO QUE FUNCIONA
        Using fTitulo As New Font("Arial", 14, FontStyle.Bold),
      fCalibreNumero As New Font("Arial", 38, FontStyle.Bold),
      fCalibreLabel As New Font("Arial", 8, FontStyle.Bold),
      fDatosLabel As New Font("Arial", 11, FontStyle.Bold),
      fDatosValor As New Font("Arial", 11),
      fNetoValue As New Font("Arial", 15, FontStyle.Bold),
      fTimestamp As New Font("Arial", 9, FontStyle.Italic)

            ' Funciones para leer de SQL (DataRow)
            Dim GetStr = Function(colName As String) As String
                             If row.Table.Columns.Contains(colName) AndAlso Not IsDBNull(row(colName)) Then
                                 Return row(colName).ToString()
                             End If
                             Return "-"
                         End Function

            Dim GetDec = Function(colName As String) As Decimal
                             Dim strVal = GetStr(colName)
                             Dim val As Decimal = 0
                             Decimal.TryParse(strVal, val)
                             Return val
                         End Function

            ' 0. LEER EL ID
            Dim codigoBin As String = GetStr("codigo")

            ' 1. CÓDIGO QR (75x75 como el que funciona)
            Dim escritorQR As New ZXing.BarcodeWriter With {.Format = ZXing.BarcodeFormat.QR_CODE}
            escritorQR.Options = New ZXing.QrCode.QrCodeEncodingOptions With {.Height = 75, .Width = 75, .Margin = 0}
            Using bmpQR As Bitmap = escritorQR.Write(codigoBin)
                If bmpQR IsNot Nothing Then
                    e.Graphics.DrawImage(bmpQR, x, y, 75, 75)
                End If
            End Using

            ' 2. RECUADRO DE CALIBRE (Mismas medidas: 80x75)
            Dim numCalibre As String = GetStr("numero")
            Dim recCalibre As New Rectangle(anchoPapel - 100, y, 80, 75)
            e.Graphics.DrawRectangle(Pens.Black, recCalibre)

            Dim tamCalLabel = e.Graphics.MeasureString("CALIBRE", fCalibreLabel)
            e.Graphics.DrawString("CALIBRE", fCalibreLabel, Brushes.Black, recCalibre.X + (80 - tamCalLabel.Width) / 2, recCalibre.Y + 4)

            Dim tamCalNum = e.Graphics.MeasureString(numCalibre, fCalibreNumero)
            e.Graphics.DrawString(numCalibre, fCalibreNumero, Brushes.Black, recCalibre.X + (80 - tamCalNum.Width) / 2, recCalibre.Y + 18)

            ' 3. IMAGEN EN EL MEDIO (CENTRADA) CON RESPALDO DE TEXTO POR SEGURIDAD
            Dim imagenCargada As Boolean = False
            Try
                ' Intenta cargar la imagen desde los recursos del proyecto (reemplaza 'logo' si tiene otro nombre en My.Resources)
                Dim imgLogo As Image = My.Resources.logo
                If imgLogo IsNot Nothing Then
                    Dim anchoImg As Integer = 180
                    Dim altoImg As Integer = 80
                    Dim xImg As Single = (anchoPapel - anchoImg) / 2
                    Dim yImg As Single = y + ((75 - altoImg) / 2)

                    e.Graphics.DrawImage(imgLogo, xImg, yImg, anchoImg, altoImg)
                    imagenCargada = True
                End If
            Catch
                ' Si ocurre algún error al cargar la imagen, imagenCargada se mantiene en False
                imagenCargada = False
            End Try

            ' Si la imagen no se pudo cargar por seguridad, dibujamos el título de texto tradicional
            If Not imagenCargada Then
                Dim titulo As String = "PALTAS EL CHEJO"
                Dim tamTitulo = e.Graphics.MeasureString(titulo, fTitulo)
                Dim xTitulo As Single = (anchoPapel - tamTitulo.Width) / 2
                Dim yTitulo As Single = y + ((75 - tamTitulo.Height) / 2)
                e.Graphics.DrawString(titulo, fTitulo, Brushes.Black, xTitulo, yTitulo)
            End If

            ' 4. LÍNEA SEPARADORA CABECERA (Saltos de 85 y 15)
            y += 85
            e.Graphics.DrawLine(Pens.Black, x, y, anchoPapel - x, y)
            y += 15

            ' 5. LECTURA Y DIBUJO DE DATOS
            Dim bruto As Decimal = GetDec("bruto")
            Dim neto As Decimal = GetDec("neto")
            Dim tara As Decimal = GetDec("tara")

            ' Campo "Proceso" activo
            Dim datos As New Dictionary(Of String, String) From {
            {"Código ID:", codigoBin},
            {"Recepción:", GetStr("recepcion")},
            {"Tipo:", GetStr("tipo")},
            {"Proceso:", GetStr("proceso")},
            {"Ubicación:", GetStr("ubicacion")},
            {"Ciclo:", GetStr("ciclo")},
            {"Productor:", GetStr("productor")},
            {"Producto:", GetStr("producto")},
            {"Variedad:", GetStr("variedad")},
            {"Calibre:", GetStr("calibre")},
            {"Kilos Brutos:", bruto.ToString("#,##0.#") & " kg"},
            {"Tara:", tara.ToString("#,##0.#") & " kg"}
        }

            ' Alineación en X = 140 y salto de Y = 22
            Dim posXValor As Integer = 140
            For Each item In datos
                e.Graphics.DrawString(item.Key, fDatosLabel, Brushes.Black, x, y)
                e.Graphics.DrawString(item.Value, fDatosValor, Brushes.Black, posXValor, y)
                y += 22
            Next

            ' 6. KILOS NETOS DESTACADOS
            y += 5
            e.Graphics.DrawLine(Pens.Gray, x, y, anchoPapel - x, y)
            y += 10
            e.Graphics.DrawString("Kilos Netos:", fDatosLabel, Brushes.Black, x, y)
            e.Graphics.DrawString(neto.ToString("#,##0.#") & " kg", fNetoValue, Brushes.Black, posXValor, y)
            y += 32
            e.Graphics.DrawLine(Pens.Gray, x, y, anchoPapel - x, y)
            y += 15

            ' 7. CÓDIGO DE BARRAS INFERIOR (100px de alto)
            Using bmpBarcode As Bitmap = GenerarImagenBarcode(codigoBin)
                If bmpBarcode IsNot Nothing Then
                    Dim anchoBarcode As Integer = anchoPapel - (x * 2)
                    e.Graphics.DrawImage(bmpBarcode, x, y, anchoBarcode, 100)
                    y += 110
                End If
            End Using

            ' 8. FECHA Y HORA REGISTRO
            Dim fechaVal As String = GetStr("fecha")
            Dim horaVal As String = GetStr("hora")
            e.Graphics.DrawString($"Fecha Reg: {fechaVal} {horaVal}", fTimestamp, Brushes.Black, x, y)
        End Using
    End Sub



    Private Function GenerarImagenBarcode(texto As String) As Bitmap
        Try
            Dim escritor As New BarcodeWriter With {
                .Format = BarcodeFormat.CODE_128
            }
            escritor.Options = New Common.EncodingOptions With {
                .Width = 350,
                .Height = 100,
                .Margin = 2
            }
            Return escritor.Write(texto)
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Private Sub dgvResumen_DataError(sender As Object, e As DataGridViewDataErrorEventArgs) Handles dgvResumen.DataError
        e.ThrowException = False
    End Sub



End Class