Imports System.IO.Ports

Public Class ucConfiguracion
    Private WithEvents PuertoPrueba As New SerialPort
    ' 1. Creamos un acumulador para que la trama no se corte
    Private acumuladorDatos As String = ""

    ' (Load y otros métodos se mantienen igual...)
    Private Sub ucConfiguracion_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' 1. Llenar Puertos COM (Datos en duro)
        cmbPuertos.Items.Clear()
        cmbPuertos.Items.AddRange(New Object() {"COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8"})

        ' 2. Llenar Baudios (Datos en duro)
        cmbBaudios.Items.Clear()
        cmbBaudios.Items.AddRange(New Object() {"2400", "4800", "9600", "19200", "38400", "115200"})

        ' 3. Intentar cargar lo que ya está guardado en Settings
        Try
            If Not String.IsNullOrEmpty(My.Settings.PuertoNombre) Then
                cmbPuertos.Text = My.Settings.PuertoNombre
            End If

            If My.Settings.Baudios > 0 Then
                cmbBaudios.Text = My.Settings.Baudios.ToString()
            Else
                cmbBaudios.Text = "2400" ' Valor por defecto
            End If
        Catch
            ' Si es la primera vez que se usa, seleccionamos el primero por defecto
            If cmbPuertos.Items.Count > 0 Then cmbPuertos.SelectedIndex = 0
            cmbBaudios.SelectedIndex = 2 ' 9600
        End Try
    End Sub

    Private Sub btnProbar_Click(sender As Object, e As EventArgs) Handles btnProbar.Click
        Try
            If PuertoPrueba.IsOpen Then PuertoPrueba.Close()
            acumuladorDatos = "" ' Limpiamos el buffer al iniciar

            PuertoPrueba.PortName = cmbPuertos.Text
            PuertoPrueba.BaudRate = CInt(cmbBaudios.Text)
            ' Configuración estándar para básculas (ajustar si es necesario)
            PuertoPrueba.DataBits = 8
            PuertoPrueba.Parity = Parity.None
            PuertoPrueba.StopBits = StopBits.One

            PuertoPrueba.Open()

            lblEstadoPrueba.Text = "⏳ Esperando trama completa..."
            lblEstadoPrueba.ForeColor = Color.Orange
        Catch ex As Exception
            MessageBox.Show("Error al abrir puerto: " & ex.Message)
        End Try
    End Sub

    Private Sub PuertoPrueba_DataReceived(sender As Object, e As SerialDataReceivedEventArgs) Handles PuertoPrueba.DataReceived
        Try
            ' 2. Leemos lo que llegó y lo sumamos al acumulador
            Dim datosEntrantes As String = PuertoPrueba.ReadExisting()
            acumuladorDatos &= datosEntrantes

            ' 3. Solo procesamos si detectamos que la trama terminó 
            ' La mayoría de básculas terminan con un salto de línea (Chr 13 o Chr 10)
            ' o tienen una longitud fija (ej: 8 caracteres)
            If acumuladorDatos.Length >= 8 OrElse datosEntrantes.Contains(vbCr) Then

                Dim tramaParaProcesar As String = acumuladorDatos
                acumuladorDatos = "" ' Vaciamos para la siguiente lectura

                ' 4. LIMPIEZA Y LOGICA DE INVERSION SEGURA
                ' Extraemos solo los dígitos, puntos y el signo menos
                Dim soloNumeros As String = System.Text.RegularExpressions.Regex.Replace(tramaParaProcesar, "[^0-9.-]", "")

                If Not String.IsNullOrEmpty(soloNumeros) Then
                    ' INVERSIÓN
                    Dim caracteres() As Char = soloNumeros.ToCharArray()
                    Array.Reverse(caracteres)
                    Dim cadenaInvertida As String = New String(caracteres)

                    ' CONVERSIÓN (Usando punto siempre como decimal)
                    Dim pesoFinal As Double = Val(cadenaInvertida.Replace(",", "."))

                    ' 5. FILTRO PARA EL "0.0" REAL
                    ' Si el peso es muy bajo (como ese 10 que mencionas), lo forzamos a 0
                    ' Ajustar este valor (10.5) según lo que veas en tus pruebas en vacío
                    If pesoFinal <= 10.5 Then pesoFinal = 0

                    Me.Invoke(Sub()
                                  lblPesoPrueba.Text = "PESO ACTUAL: " & pesoFinal.ToString("N1") & " kg"
                                  lblTramaOriginal.Text = "RAW: " & tramaParaProcesar.Trim()
                                  lblEstadoPrueba.Text = "✅ Datos Recibidos"
                                  lblEstadoPrueba.ForeColor = Color.Green
                              End Sub)
                End If
            End If
        Catch ex As Exception
            ' Evitar que el programa se cierre si hay un error de casteo
        End Try
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        ' Validar que se haya seleccionado algo
        If cmbPuertos.SelectedItem Is Nothing Or cmbBaudios.SelectedItem Is Nothing Then
            MessageBox.Show("Por favor seleccione un Puerto y Baudios válidos.")
            Return
        End If

        ' 1. Cerramos el puerto de prueba si quedó abierto
        If PuertoPrueba.IsOpen Then PuertoPrueba.Close()

        ' 2. GUARDAR DATOS DEL COMBOBOX EN SETTINGS
        My.Settings.PuertoNombre = cmbPuertos.Text
        My.Settings.Baudios = CInt(cmbBaudios.Text)
        My.Settings.Save() ' <--- Esto es vital para que persista

        ' 3. NOTIFICAR AL FORM1
        ' Buscamos el formulario padre y ejecutamos su conexión real
        Dim frmPadre = TryCast(Me.FindForm(), Form1)
        If frmPadre IsNot Nothing Then
            frmPadre.ConectarBascula()
            MessageBox.Show("Configuración guardada y conexión reiniciada con " & My.Settings.PuertoNombre)
        End If
    End Sub

    Private Sub cmbPuertos_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbPuertos.SelectedIndexChanged

    End Sub

    ' ====================================================================
    '  SECCIÓN BASE DE DATOS
    '  Los campos quedan bloqueados hasta pulsar "Editar", que pide la
    '  contraseña actual de la base (si hay una configurada).
    ' ====================================================================
    ' Las pestañas, campos y botones están en ucConfiguracion.Designer.vb (visibles en Visual Studio)

    Protected Overrides Sub OnLoad(e As EventArgs)
        MyBase.OnLoad(e)
        If Me.DesignMode Then Return
        MostrarConfigBD(ConfigConexion.Cargar())
        BloquearBD(True)
    End Sub

    Private Sub tabsConfig_SelectedIndexChanged(sender As Object, e As EventArgs) Handles tabsConfig.SelectedIndexChanged
        ' Al salir de "Báscula" se cierra el puerto de prueba para no dejarlo tomado
        If tabsConfig.SelectedTab IsNot tabBascula AndAlso PuertoPrueba.IsOpen Then PuertoPrueba.Close()
    End Sub

    Private Sub MostrarConfigBD(cfg As ConfigConexion)
        txtServidor.Text = cfg.Servidor
        txtPuerto.Text = cfg.Puerto.ToString()
        txtBase.Text = cfg.BaseDatos
        txtUsuario.Text = cfg.Usuario
        txtClave.Text = cfg.Password
        If ConfigConexion.ExisteArchivo Then
            EstadoBD("Configurado: base '" & cfg.BaseDatos & "' en " & cfg.Servidor & ". Pulse Editar para cambiarla.", Color.Black)
        Else
            EstadoBD("Sin configuración guardada en este PC: complete los datos y guarde.", Color.DarkOrange)
        End If
    End Sub

    Private Sub BloquearBD(bloquear As Boolean)
        For Each t In {txtServidor, txtPuerto, txtBase, txtUsuario, txtClave}
            t.ReadOnly = bloquear
        Next
        btnProbarBD.Enabled = Not bloquear
        btnGuardarBD.Enabled = Not bloquear
        btnEditarBD.Enabled = bloquear
    End Sub

    Private Sub EstadoBD(texto As String, color As Color)
        lblEstadoBD.Text = texto
        lblEstadoBD.ForeColor = color
    End Sub

    Private Function LeerConfigBD() As ConfigConexion
        Dim puerto As Integer
        If Not Integer.TryParse(txtPuerto.Text.Trim(), puerto) OrElse puerto <= 0 OrElse puerto > 65535 Then
            EstadoBD("El puerto debe ser un número (normalmente 3306).", Color.Red)
            Return Nothing
        End If
        If txtServidor.Text.Trim() = "" OrElse txtBase.Text.Trim() = "" OrElse txtUsuario.Text.Trim() = "" Then
            EstadoBD("Servidor, base y usuario son obligatorios.", Color.Red)
            Return Nothing
        End If
        Return New ConfigConexion With {
            .Servidor = txtServidor.Text.Trim(), .Puerto = puerto,
            .BaseDatos = txtBase.Text.Trim(), .Usuario = txtUsuario.Text.Trim(),
            .Password = txtClave.Text}
    End Function

    Private Sub btnEditarBD_Click(sender As Object, e As EventArgs) Handles btnEditarBD.Click
        Dim actual = ConfigConexion.Cargar()
        ' Si ya hay una contraseña guardada, solo quien la conoce puede cambiar la conexión
        If ConfigConexion.ExisteArchivo AndAlso actual.Password <> "" Then
            Dim ingresada = PedirClave("Ingrese la contraseña actual de la base de datos:")
            If ingresada Is Nothing Then Return
            If ingresada <> actual.Password Then
                EstadoBD("Contraseña incorrecta.", Color.Red)
                Return
            End If
        End If
        BloquearBD(False)
        EstadoBD("Edite los datos, pulse Probar y luego Guardar.", Color.Black)
    End Sub

    Private Sub btnProbarBD_Click(sender As Object, e As EventArgs) Handles btnProbarBD.Click
        Dim cfg = LeerConfigBD()
        If cfg Is Nothing Then Return
        Me.Cursor = Cursors.WaitCursor
        Dim err = cfg.Probar()
        Me.Cursor = Cursors.Default
        If err Is Nothing Then
            EstadoBD("✅ Conexión correcta.", Color.Green)
        Else
            EstadoBD("❌ No conecta: " & err, Color.Red)
        End If
    End Sub

    Private Sub btnGuardarBD_Click(sender As Object, e As EventArgs) Handles btnGuardarBD.Click
        Dim cfg = LeerConfigBD()
        If cfg Is Nothing Then Return

        Me.Cursor = Cursors.WaitCursor
        Dim err = cfg.Probar()
        Me.Cursor = Cursors.Default
        If err IsNot Nothing Then
            Dim r = MessageBox.Show("No se pudo conectar con estos datos:" & vbCrLf & err & vbCrLf & vbCrLf &
                                    "¿Guardar de todos modos?", "Base de datos",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            If r <> DialogResult.Yes Then Return
        End If

        Try
            cfg.Guardar()
            ConexionBD.AplicarConfiguracion(cfg)
        Catch ex As Exception
            EstadoBD("❌ No se pudo guardar: " & ex.Message, Color.Red)
            Return
        End Try

        BloquearBD(True)
        If err Is Nothing Then
            EstadoBD("✅ Guardado. El sistema ya usa '" & cfg.BaseDatos & "' en " & cfg.Servidor & ".", Color.Green)
        Else
            EstadoBD("Guardado, pero la conexión no funciona todavía.", Color.DarkOrange)
        End If
    End Sub

    ''' <summary>Pequeño diálogo con texto oculto. Devuelve Nothing si se cancela.</summary>
    Private Function PedirClave(mensaje As String) As String
        Using f As New Form With {
                .Text = "Base de datos", .FormBorderStyle = FormBorderStyle.FixedDialog,
                .StartPosition = FormStartPosition.CenterParent, .MinimizeBox = False, .MaximizeBox = False,
                .ClientSize = New Size(520, 200), .Font = New Font("Microsoft Sans Serif", 13.8!)}
            Dim lbl As New Label With {.Text = mensaje, .AutoSize = True, .Location = New Point(20, 20)}
            Dim txt As New TextBox With {.UseSystemPasswordChar = True, .Location = New Point(20, 65), .Width = 480}
            Dim ok As New Button With {.Text = "Aceptar", .DialogResult = DialogResult.OK, .Location = New Point(220, 120), .Size = New Size(135, 55)}
            Dim cancel As New Button With {.Text = "Cancelar", .DialogResult = DialogResult.Cancel, .Location = New Point(365, 120), .Size = New Size(135, 55)}
            f.Controls.AddRange(New Control() {lbl, txt, ok, cancel})
            f.AcceptButton = ok
            f.CancelButton = cancel
            Return If(f.ShowDialog(Me.FindForm()) = DialogResult.OK, txt.Text, Nothing)
        End Using
    End Function
End Class
