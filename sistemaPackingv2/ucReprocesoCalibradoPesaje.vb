Imports MySql.Data.MySqlClient

Public Class ucReprocesoCalibradoPesaje
    Inherits System.Windows.Forms.UserControl

    Private _idReproceso As Integer

    Enum PasoReproceso
        Busqueda = 0
        Pesaje = 1
        Ubicacion = 2
    End Enum

    Private CantidadTotalAProcesar As Integer = 0
    Private sesionActual As New SesionPesaje()
    Private controlPesajeUnico As ucPesaje
    Private listaDatosCalibrado As New List(Of Dictionary(Of String, String))

    ' Controles internos del flujo para gestionarlos de forma limpia
    Private ucValidacionRepro As ucReprocesoCalibradoValidacion
    'Private pnlContenedorPesaje As New Panel()
    Private ucUbicacionRepro As ucUbicacion

    ' Constructor que recibe el ID del reproceso seleccionado
    Public Sub New(idReproceso As Integer)
        InitializeComponent()
        _idReproceso = idReproceso
        InicializarFlujoUI()
    End Sub

    Private Sub InicializarFlujoUI()
        Me.Controls.Clear()

        ' 1. Control de Validación inicial (Búsqueda y selección de bines del reproceso)
        ucValidacionRepro = New ucReprocesoCalibradoValidacion(_idReproceso)
        ucValidacionRepro.Dock = DockStyle.Fill
        AddHandler ucValidacionRepro.LoteValidado, AddressOf ucValidacionRepro_LoteValidado
        Me.Controls.Add(ucValidacionRepro)

        ' 2. Panel contenedor para el pesaje dinámico (ucPesaje)
        pnlContenedorPesaje.Dock = DockStyle.Fill
        pnlContenedorPesaje.Visible = False
        Me.Controls.Add(pnlContenedorPesaje)

        ' 3. Control de Ubicación final
        ucUbicacionRepro = New ucUbicacion()
        ucUbicacionRepro.Dock = DockStyle.Fill
        ucUbicacionRepro.Visible = False
        Me.Controls.Add(ucUbicacionRepro)
    End Sub

    ' Gestión de visibilidad entre pasos
    Public Sub GestionarPasos(paso As PasoReproceso)
        ucValidacionRepro.Visible = False
        pnlContenedorPesaje.Visible = False
        ucUbicacionRepro.Visible = False

        Select Case paso
            Case PasoReproceso.Busqueda
                ucValidacionRepro.Visible = True
                ucValidacionRepro.BringToFront()
            Case PasoReproceso.Pesaje
                pnlContenedorPesaje.Visible = True
                pnlContenedorPesaje.BringToFront()
            Case PasoReproceso.Ubicacion
                ucUbicacionRepro.Visible = True
                ucUbicacionRepro.BringToFront()
        End Select
    End Sub

    ' 1. CUANDO SE VALIDAN LOS BINES EN LA VISTA ANTERIOR
    Private Sub ucValidacionRepro_LoteValidado(lotes As List(Of DataRow))
        CantidadTotalAProcesar = lotes.Count
        listaDatosCalibrado.Clear()

        For Each row In lotes
            Dim infoCalibrado As New Dictionary(Of String, String) From {
                {"ID_CAL", row("id").ToString()},
                {"Proceso", row("proceso").ToString()},
                {"Productor", If(row.Table.Columns.Contains("productor"), row("productor").ToString(), "N/A")},
                {"Producto", row("producto").ToString()},
                {"Variedad", row("variedad").ToString()},
                {"Calibre", row("calibre").ToString()}
            }
            listaDatosCalibrado.Add(infoCalibrado)
        Next

        ' Inicializamos la sesión matemática de pesos
        sesionActual.IniciarNuevaSesion(CantidadTotalAProcesar, listaDatosCalibrado(0))

        ' Configuramos el control visual de pesaje para el primer bin
        pnlContenedorPesaje.Controls.Clear()
        controlPesajeUnico = New ucPesaje()
        controlPesajeUnico.Name = "ucPesajePrincipal"
        controlPesajeUnico.Dock = DockStyle.Fill

        controlPesajeUnico.ConfigurarVista(ucPesaje.ModoVista.Calibrado, listaDatosCalibrado(0))
        controlPesajeUnico.Titulo = "📦 CONTENEDOR #1 (REPROCESO)"

        AddHandler controlPesajeUnico.ContenedorProcesado, AddressOf ProcesarCapturaContenedor
        pnlContenedorPesaje.Controls.Add(controlPesajeUnico)

        GestionarPasos(PasoReproceso.Pesaje)
    End Sub

    ' 2. CUANDO EL OPERARIO PRESIONA EL BOTÓN CAPTURAR EN EL PESAJE
    Private Sub ProcesarCapturaContenedor()
        Dim totalRealBascula As Double = BasculaManager.Instancia.PesoActual

        Dim brutoDeBalanza As Double = 0
        If Not Double.TryParse(controlPesajeUnico.Peso, brutoDeBalanza) OrElse brutoDeBalanza <= 0 Then
            MessageBox.Show("No se ha detectado un aumento de carga en la báscula." & vbCrLf &
                            "Por favor, verifique el pesaje.",
                            "Aviso de Carga", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return
        End If

        ' Registramos el pesaje en la sesión
        If Not sesionActual.RegistrarPesaje(totalRealBascula, controlPesajeUnico.TaraSeleccionada, controlPesajeUnico.IdContenedorSeleccionado, brutoDeBalanza) Then Return

        If sesionActual.CicloCompleto Then
            FinalizarYEnviarAUbicacion()
        Else
            ' Preparamos el control para el siguiente bin del lote
            controlPesajeUnico.PesoAcumuladoBinesAnteriores = totalRealBascula
            Dim indiceSiguiente As Integer = sesionActual.PesajesCompletados.Count

            controlPesajeUnico.ConfigurarVista(ucPesaje.ModoVista.Calibrado, listaDatosCalibrado(indiceSiguiente))
            controlPesajeUnico.Titulo = "📦 CONTENEDOR #" & (indiceSiguiente + 1) & " (REPROCESO)"
            controlPesajeUnico.Refresh()
        End If
    End Sub

    ' 3. ENVÍO FINAL HACIA LA PANTALLA DE UBICACIÓN
    Private Sub FinalizarYEnviarAUbicacion()

        Dim loteParaGuardar As New List(Of Dictionary(Of String, String))

        For i As Integer = 0 To sesionActual.PesajesCompletados.Count - 1
            Dim pesajeFinal = sesionActual.PesajesCompletados(i)
            Dim datosOriginales = listaDatosCalibrado(i)

            Dim info As New Dictionary(Of String, String) From {
                {"ID_CAL", datosOriginales("ID_CAL")},
                {"Producto", datosOriginales("Producto")},
                {"Variedad", datosOriginales("Variedad")},
                {"Calibre", datosOriginales("Calibre")},
                {"idTipoCont", pesajeFinal.IdContenedor.ToString()},
                {"Bruto", pesajeFinal.PesoBruto.ToString("F2")},
                {"Neto", pesajeFinal.PesoNeto.ToString("F2")}
            }
            loteParaGuardar.Add(info)
        Next

        ' Reutilizamos tu ucUbicacion existente para registrar el almacenamiento final
        ucUbicacionRepro.RecibirDatosParaGuardar(loteParaGuardar)
        GestionarPasos(PasoReproceso.Ubicacion)
    End Sub

End Class