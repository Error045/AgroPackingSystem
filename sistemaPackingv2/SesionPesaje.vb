Public Class SesionPesaje
    ' --- CONFIGURACIÓN DEL LOTE ---
    Public Property LimiteBines As Integer = 1
    Public Property DiccionarioCabecera As New Dictionary(Of String, String)

    ' --- ESTADO GLOBAL ---
    Public Property PesoAcumuladoAnterior As Double = 0.0

    ' --- RESULTADOS (Lo que antes sacabas de los controles visuales) ---
    Public Property PesajesCompletados As New List(Of PesajeFinal)

    ' Propiedad para saber si ya terminamos
    Public ReadOnly Property CicloCompleto As Boolean
        Get
            Return PesajesCompletados.Count >= LimiteBines
        End Get
    End Property

    ' Diferencia máxima (kg) entre el peso mostrado (promedio) y la lectura que se guarda
    Private Const TOLERANCIA_ESTABILIDAD As Double = 5.0

    ' Registra un peso individual. Devuelve False, sin guardar nada, si el peso no es válido.
    ' La pantalla valida el peso MOSTRADO (promedio de lecturas), pero aquí llega la lectura
    ' directa de la báscula: si la carga se movió o se retiraron bines, el resultado puede ser
    ' negativo o no corresponder al bin. Por eso se valida el valor que realmente se guarda.
    Public Function RegistrarPesaje(pesoBrutoBalanza As Double, taraSeleccionada As Double, idContenedor As Integer, pesoMostrado As Double) As Boolean
        ' 1. Calculamos el bruto real de ESTE bin restando lo que pesaba la balanza antes
        Dim brutoIndividual As Double = pesoBrutoBalanza - PesoAcumuladoAnterior
        Dim netoIndividual As Double = brutoIndividual - taraSeleccionada

        If Double.IsNaN(brutoIndividual) OrElse Double.IsInfinity(brutoIndividual) OrElse brutoIndividual <= taraSeleccionada Then
            MessageBox.Show($"El peso calculado para este contenedor es {brutoIndividual:N1} kg y no supera su tara ({taraSeleccionada:N1} kg)." & vbCrLf &
                            "No se registró. Verifique que los bines anteriores sigan en la báscula y vuelva a capturar.",
                            "Peso no válido", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return False
        End If

        If Math.Abs(brutoIndividual - pesoMostrado) > TOLERANCIA_ESTABILIDAD Then
            MessageBox.Show($"La báscula no está estable: en pantalla {pesoMostrado:N1} kg, lectura actual {brutoIndividual:N1} kg." & vbCrLf &
                            "No se registró. Espere a que el peso se detenga y vuelva a capturar.",
                            "Peso inestable", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return False
        End If

        ' 2. Creamos el objeto final (Igual que como lo hacías antes en MostrarResumen)
        Dim p As New PesajeFinal()
        p.Titulo = "📦 CONTENEDOR #" & (PesajesCompletados.Count + 1)
        p.IdContenedor = idContenedor
        p.Tara = taraSeleccionada
        p.PesoBruto = brutoIndividual
        p.PesoNeto = netoIndividual

        ' 3. Lo guardamos en la lista de memoria
        PesajesCompletados.Add(p)

        ' 4. Actualizamos el acumulado para el SIGUIENTE bin
        PesoAcumuladoAnterior = pesoBrutoBalanza
        Return True
    End Function

    Public Sub IniciarNuevaSesion(cantidad As Integer, cabecera As Dictionary(Of String, String))
        LimiteBines = cantidad
        DiccionarioCabecera = cabecera
        PesoAcumuladoAnterior = 0.0
        PesajesCompletados.Clear()
    End Sub
End Class