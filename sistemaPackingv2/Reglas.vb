Imports System.Linq

' =====================================================================
' REGLAS DE TRASPASO ENTRE BINS
' Para agregar un caso nuevo: crea otra clase que implemente
' IReglaMovimiento y súmala a la lista _reglas de ServicioMovimientos.
' =====================================================================

Public Class ReglaBinActivo
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        If Not ctx.Origen.Activo OrElse Not ctx.Destino.Activo Then
            Return ResultadoRegla.Bloquear("Uno de los bins está inactivo.")
        End If
        ' Hay bins con estado "Salida de Packing" que siguen con estado = 1
        If ctx.Origen.EstadoId = EstadoDespachado OrElse ctx.Destino.EstadoId = EstadoDespachado Then
            Return ResultadoRegla.Bloquear("Uno de los bins figura como despachado (Salida de Packing).")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

Public Class ReglaMismoProductoVariedad
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        If ctx.Origen.ProductoId <> ctx.Destino.ProductoId OrElse
           ctx.Origen.VariedadId <> ctx.Destino.VariedadId Then
            Return ResultadoRegla.Bloquear("Los bins tienen distinto producto o variedad.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

Public Class ReglaMismoCalibre
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        If ctx.Origen.CalibreId <> ctx.Destino.CalibreId Then
            Return ResultadoRegla.Bloquear("Los bins tienen distinto calibre.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' Compra (proveedor) con compra: se puede. Servicio con servicio: se puede.
' Compra con servicio: nunca.
Public Class ReglaGrupoMezcla
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        Dim grupos = ctx.Origen.Composicion.Concat(ctx.Destino.Composicion).
                         Select(Function(c) c.GrupoMezcla).Distinct().Count()
        If grupos > 1 Then
            Return ResultadoRegla.Bloquear("No se puede mezclar fruta de compra con fruta de servicio.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' En servicio solo se mezclan recepciones del mismo dueño.
Public Class ReglaMismoDueno
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        Dim todos = ctx.Origen.Composicion.Concat(ctx.Destino.Composicion).ToList()
        If todos.Any(Function(c) c.SoloMismoDueno) AndAlso
           todos.Select(Function(c) c.PersonaId).Distinct().Count() > 1 Then
            Return ResultadoRegla.Bloquear("En servicio solo se puede mezclar fruta del mismo dueño.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' Sin composición no hay trazabilidad (falta la carga inicial del script SQL)
Public Class ReglaTrazabilidadCompleta
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        If ctx.Origen.Composicion.Count = 0 Then
            Return ResultadoRegla.Bloquear("El bin origen no tiene composición registrada.")
        End If
        If ctx.Destino.Neto > 0 AndAlso ctx.Destino.Composicion.Count = 0 Then
            Return ResultadoRegla.Bloquear("El bin destino tiene fruta pero no tiene composición registrada.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

Public Class ReglaKilosDisponibles
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        If ctx.Kilos <= 0 Then
            Return ResultadoRegla.Bloquear("Los kilos deben ser mayores a cero.")
        End If
        If ctx.Kilos > ctx.Origen.Neto Then
            Return ResultadoRegla.Bloquear($"El bin origen solo tiene {ctx.Origen.Neto:N2} kg netos.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' Ejemplo de ADVERTENCIA (no bloquea; el operador confirma y queda registrado)
Public Class ReglaOrigenQuedaVacio
    Implements IReglaMovimiento

    Public Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla Implements IReglaMovimiento.Evaluar
        If ctx.Kilos > 0 AndAlso Math.Abs(ctx.Origen.Neto - ctx.Kilos) <= 0.01D Then
            Return ResultadoRegla.Advertir("El bin origen quedará vacío.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class
