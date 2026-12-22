Imports System.Collections.Generic
Imports System.Linq

' =====================================================================
' MODELOS DE LA GUÍA
' =====================================================================
Public Class TipoSalidaInfo
    Public Property Id As Integer
    Public Property Nombre As String
    Public Property GrupoRequerido As Integer          ' 0 = cualquiera, 1 = compra, 2 = servicio
    Public Property RequiereDestinatario As Boolean
    Public Property CobraServicio As Boolean
    Public Property SacaInventario As Boolean = True   ' False = guía interna (ej. Repesaje): los bins no salen
End Class

Public Class GuiaInfo
    Public Property Id As Integer
    Public Property Numero As Integer                  ' 0 mientras es borrador
    Public Property Estado As String                   ' BORRADOR / EMITIDA / ANULADA
    Public Property PersonaId As Integer               ' 0 = sin destinatario
    Public Property Facturada As Boolean
    Public Property TipoSalida As TipoSalidaInfo
End Class

Public Class ContextoGuia
    Public Property Guia As GuiaInfo
    Public Property Bin As BinInfo
    Public Property OtrosBines As New List(Of BinInfo)
    Public Property OtraGuia As String = ""            ' vacío = no está en otra guía
    Public Property PrecioId As Integer                ' 0 = el bin no tiene precio
End Class

Public Interface IReglaGuia
    Function Evaluar(ctx As ContextoGuia) As ResultadoRegla
End Interface

' =====================================================================
' REGLAS. Para un caso nuevo: crea otra clase y súmala a la lista
' _reglas de ServicioGuias.
' =====================================================================

Public Class ReglaBinDespachable
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        Dim b = ctx.Bin
        If b.EstadoId = EstadoDespachado Then
            Return ResultadoRegla.Bloquear($"Bin {b.Id}: ya fue despachado.")
        End If
        If Not b.Activo Then
            Return ResultadoRegla.Bloquear($"Bin {b.Id}: está inactivo.")
        End If
        If b.Neto <= 0 Then
            Return ResultadoRegla.Bloquear($"Bin {b.Id}: no tiene fruta.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

Public Class ReglaBinNoEnOtraGuia
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        If ctx.OtraGuia <> "" Then
            Return ResultadoRegla.Bloquear($"Bin {ctx.Bin.Id}: ya está en la guía {ctx.OtraGuia}.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

Public Class ReglaTrazabilidadGuia
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        If ctx.Bin.Composicion.Count = 0 Then
            Return ResultadoRegla.Bloquear($"Bin {ctx.Bin.Id}: no tiene composición (de qué recepción viene).")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' Venta solo con fruta de compra; servicio solo con fruta de servicio
Public Class ReglaGrupoTipoSalida
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        Dim req = ctx.Guia.TipoSalida.GrupoRequerido
        If req > 0 AndAlso ctx.Bin.Composicion.Any(Function(c) c.GrupoMezcla <> req) Then
            Dim que = If(req = 1, "fruta de compra", "fruta de servicio")
            Return ResultadoRegla.Bloquear(
                $"Bin {ctx.Bin.Id}: el tipo de salida '{ctx.Guia.TipoSalida.Nombre}' solo admite {que}.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' Una misma guía no puede mezclar compra con servicio, ni dueños distintos en servicio
Public Class ReglaGuiaHomogenea
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        ' Guía interna: la fruta no sale ni se cobra, puede ir de todo junto
        If Not ctx.Guia.TipoSalida.SacaInventario Then Return ResultadoRegla.Ok()

        Dim todos As New List(Of ComposicionItem)(ctx.Bin.Composicion)
        For Each o In ctx.OtrosBines
            todos.AddRange(o.Composicion)
        Next

        If todos.Select(Function(c) c.GrupoMezcla).Distinct().Count() > 1 Then
            Return ResultadoRegla.Bloquear(
                $"Bin {ctx.Bin.Id}: una guía no puede mezclar fruta de compra con fruta de servicio.")
        End If
        If todos.Any(Function(c) c.SoloMismoDueno) AndAlso
           todos.Select(Function(c) c.PersonaId).Distinct().Count() > 1 Then
            Return ResultadoRegla.Bloquear(
                $"Bin {ctx.Bin.Id}: una guía de servicio solo puede llevar fruta de un mismo dueño.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' En servicio, el destinatario de la guía debe ser el dueño de la fruta
Public Class ReglaDuenoDestinatario
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        If ctx.Guia.TipoSalida.SacaInventario AndAlso ctx.Guia.PersonaId > 0 AndAlso
           ctx.Bin.Composicion.Any(Function(c) c.SoloMismoDueno AndAlso c.PersonaId <> ctx.Guia.PersonaId) Then
            Return ResultadoRegla.Bloquear(
                $"Bin {ctx.Bin.Id}: pertenece a un dueño distinto del destinatario de la guía.")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class

' ADVERTENCIA: sin precio no se puede calcular el cobro
Public Class ReglaBinSinPrecio
    Implements IReglaGuia

    Public Function Evaluar(ctx As ContextoGuia) As ResultadoRegla Implements IReglaGuia.Evaluar
        If ctx.Guia.TipoSalida.CobraServicio AndAlso ctx.PrecioId = 0 Then
            Return ResultadoRegla.Advertir($"Bin {ctx.Bin.Id}: no tiene precio registrado (no se podrá cobrar).")
        End If
        Return ResultadoRegla.Ok()
    End Function
End Class
