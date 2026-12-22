Imports System.Collections.Generic

' =====================================================================
' CONFIGURACIÓN: completa los valores marcados con TODO
' =====================================================================
Public Module ConfigBins

    ' Estado "Vacío (traspasado)": se crea con 02_script_guias.sql (id 18)
    Public Const EstadoVacio As Integer = 18

    ' Estado "En Reproceso": bin de origen tomado por un reproceso.
    ' Se crea con docs/sql/2026-12-18_fusion_y_cuadratura.sql (id 20).
    ' No usar 18: ese id es "Vacío (traspasado)".
    Public Const EstadoEnReproceso As Integer = 20

    ' Otros estados de estados_contenedores que usa el repesaje en bloque
    Public Const EstadoEnProceso As Integer = 2
    Public Const EstadoProcesado As Integer = 3
    Public Const EstadoProcesadoPallet As Integer = 8
    Public Const EstadoDesecho As Integer = 12
    Public Const EstadoRepesaje As Integer = 16

    ' Estado "Salida de Packing" (ya existe en estados_contenedores)
    Public Const EstadoDespachado As Integer = 17

    ' Estados de cámara (estados_contenedores) y funciones de ubicación (tipos_ubicaciones.funciones_id).
    ' Al mover un bin, el estado acompaña a la ubicación: frío -> 6, maduración -> 14, Salida -> 17.
    Public Const EstadoCamaraFrio As Integer = 6
    Public Const EstadoCamaraMaduracion As Integer = 14
    Public Const FuncionCamaraFrio As Integer = 5        ' Camara 4, Camara 5
    Public Const FuncionCamaraMaduracion As Integer = 7  ' Camara 1, 2, 3
    Public Const FuncionSalida As Integer = 8            ' Salida

    ' TODO: confirmar si productos_precios.precio es POR KILO (True) o POR BIN (False)
    Public Const PrecioPorKilo As Boolean = True

    ' Estado que tiene un bin con fruta ubicado en cámara (ucUbicacion usa 6).
    ' Se aplica cuando un bin "vacío" vuelve a recibir fruta.
    Public Const EstadoConFruta As Integer = 6

    ' TODO: id de un tipo de movimiento "Reajuste por ganancia de peso"
    ' (efecto suma). Mientras sea 0, repesar un bin que PESA MÁS se rechaza.
    Public Const TipoGananciaPeso As Integer = 8   ' 8 = "Merma Deshidratación" (efecto suma): ajuste cuando un bin pesa más

    ' TODO: enlazar con tu variable global de sesión de usuario
    Public UsuarioActualId As Integer = 1

End Module

' Ids de tipos_movimientos (según tu catálogo)
Public Enum TipoMov
    TrasladoInterno = 3
    EntradaConsolidacion = 5
    SalidaConsolidacion = 6
    MermaReajuste = 7
    SalidaPacking = 15
    ReingresoAnulacion = 16   ' se crea con 02_script_guias.sql
End Enum

' =====================================================================
' MODELOS
' =====================================================================
Public Class ComposicionItem
    Public Property RecepcionId As Integer
    Public Property PersonaId As Integer
    Public Property GrupoMezcla As Integer
    Public Property SoloMismoDueno As Boolean
    Public Property Kilos As Decimal
End Class

' Bin leído y BLOQUEADO dentro de una transacción (para operar)
Public Class BinInfo
    Public Property Id As Integer
    Public Property ProductoId As Integer
    Public Property VariedadId As Integer
    Public Property CalibreId As Integer
    Public Property TipoContenedorId As Integer
    Public Property UbicacionId As Integer
    Public Property EstadoId As Integer
    Public Property Ciclo As Integer
    Public Property Activo As Boolean
    Public Property Tara As Decimal
    Public Property Neto As Decimal
    Public Property Bruto As Decimal
    Public Property Composicion As New List(Of ComposicionItem)
End Class

' Un bin dentro de un repesaje en bloque
Public Class RepesajeItem
    Public Property BinId As Integer
    Public Property Tara As Decimal
    Public Property NetoAnterior As Decimal
    Public Property Capacidad As Decimal       ' kg netos máximos del envase
    Public Property NetoNuevo As Decimal?      ' Nothing = aún no se captura el peso
End Class

' Bin para mostrar en pantalla (con nombres)
Public Class ResumenBin
    Public Property Id As Integer
    Public Property Producto As String
    Public Property Variedad As String
    Public Property Calibre As String
    Public Property CalibreId As Integer
    Public Property Ubicacion As String
    Public Property Estado As String
    Public Property EstadoId As Integer
    Public Property Ciclo As Integer
    Public Property Activo As Boolean
    Public Property TipoContenedor As String
    Public Property Capacidad As Decimal
    Public Property Tara As Decimal
    Public Property Neto As Decimal
    Public Property Bruto As Decimal
End Class

' =====================================================================
' MOTOR DE REGLAS
' =====================================================================
Public Enum Severidad
    Ok = 0
    Advertencia = 1   ' se puede seguir con confirmación; queda registrado
    Bloqueo = 2       ' no se permite
End Enum

Public Class ResultadoRegla
    Public Property Severidad As Severidad
    Public Property Mensaje As String

    Public Shared Function Ok() As ResultadoRegla
        Return New ResultadoRegla With {.Severidad = Severidad.Ok, .Mensaje = ""}
    End Function

    Public Shared Function Bloquear(mensaje As String) As ResultadoRegla
        Return New ResultadoRegla With {.Severidad = Severidad.Bloqueo, .Mensaje = mensaje}
    End Function

    Public Shared Function Advertir(mensaje As String) As ResultadoRegla
        Return New ResultadoRegla With {.Severidad = Severidad.Advertencia, .Mensaje = mensaje}
    End Function
End Class

Public Class ContextoMovimiento
    Public Property Origen As BinInfo
    Public Property Destino As BinInfo
    Public Property Kilos As Decimal
End Class

Public Interface IReglaMovimiento
    Function Evaluar(ctx As ContextoMovimiento) As ResultadoRegla
End Interface
