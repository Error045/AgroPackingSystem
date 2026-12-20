Imports System.Collections.Generic
Imports System.Linq
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

' =====================================================================
' OCUPACIÓN DE CÁMARAS Y PATIOS: una sola regla para todo el sistema.
'
'  - Ocupa lugar lo que está guardado en cámara: bins y pallets activos
'    en estado 6 (Ingreso Cámara Frío) o 14 (Ingreso Cámara Maduración).
'    Las demás fases (recepción, proceso, calibrado...) son de paso y no cuentan.
'  - Bins y pallets comparten la capacidad: cada uno ocupa 1 lugar.
'  - Capacidad 0 = sin tope (ej. "Salida"): nunca se valida.
'  - Si una cámara se llena, se AVISA y el operario decide (no se bloquea).
'
' La ocupación no se guarda: se cuenta en el momento, así que queda al día
' sola con cada movimiento de bins y pallets.
' =====================================================================
Public Module OcupacionUbicaciones

    Public Const EstadosQueOcupan As String = "6, 14"

    ''' <summary>
    ''' Subconsulta (tipos_ubicaciones_id, Ocupados) para usar en un LEFT JOIN.
    ''' </summary>
    Public Function SubconsultaOcupados() As String
        Return "(SELECT tipos_ubicaciones_id, SUM(n) AS Ocupados FROM (" &
               "   SELECT tipos_ubicaciones_id, COUNT(*) AS n FROM contenedores " &
               "   WHERE estado = 1 AND estados_contenedores_id IN (" & EstadosQueOcupan & ") " &
               "   GROUP BY tipos_ubicaciones_id " &
               "   UNION ALL " &
               "   SELECT tipos_ubicaciones_id, COUNT(*) AS n FROM pallets " &
               "   WHERE estado = 1 AND estados_contenedores_id IN (" & EstadosQueOcupan & ") " &
               "   GROUP BY tipos_ubicaciones_id" &
               ") x GROUP BY tipos_ubicaciones_id)"
    End Function

    ''' <summary>
    ''' Columna "Camara 4 (Disp: 13)" / "Salida (sin límite)" / "Camara 4 (llena: 210/200)".
    ''' aliasU = alias de tipos_ubicaciones; aliasO = alias de SubconsultaOcupados.
    ''' </summary>
    Public Function ColumnaNombre(aliasU As String, aliasO As String) As String
        Dim ocup = $"IFNULL({aliasO}.Ocupados, 0)"
        Return $"CASE WHEN {aliasU}.capacidad <= 0 THEN CONCAT({aliasU}.nombre, ' (sin límite)') " &
               $"WHEN {ocup} >= {aliasU}.capacidad THEN CONCAT({aliasU}.nombre, ' (llena: ', {ocup}, '/', {aliasU}.capacidad, ')') " &
               $"ELSE CONCAT({aliasU}.nombre, ' (Disp: ', {aliasU}.capacidad - {ocup}, ')') END"
    End Function

    ''' <summary>
    ''' Revisa si al llegar estos bins/pallets alguna ubicación supera su capacidad.
    ''' nuevos: id de ubicación -> cantidad que llega. Devuelve el aviso, o Nothing si hay espacio.
    ''' </summary>
    Public Function AvisoCapacidad(nuevos As Dictionary(Of Integer, Integer)) As String
        If nuevos Is Nothing OrElse nuevos.Count = 0 Then Return Nothing
        Dim ids = String.Join(",", nuevos.Keys.Select(Function(k) k.ToString()))
        Dim sql = $"SELECT u.id, u.nombre, u.capacidad, IFNULL(o.Ocupados, 0) AS ocupados " &
                  $"FROM tipos_ubicaciones u LEFT JOIN {SubconsultaOcupados()} o ON o.tipos_ubicaciones_id = u.id " &
                  $"WHERE u.id IN ({ids})"
        Dim dt = ConexionBD.ObtenerDatos(sql)

        Dim lineas As New List(Of String)
        For Each r As DataRow In dt.Rows
            Dim capacidad = Convert.ToInt32(r("capacidad"))
            If capacidad <= 0 Then Continue For   ' sin tope
            Dim ocupados = Convert.ToInt32(r("ocupados"))
            Dim llegan = nuevos(Convert.ToInt32(r("id")))
            If ocupados + llegan > capacidad Then
                lineas.Add($"• {r("nombre")}: tiene {ocupados} de {capacidad}; con estos {llegan} quedaría en {ocupados + llegan}.")
            End If
        Next
        If lineas.Count = 0 Then Return Nothing
        Return "Ubicación sin espacio suficiente:" & vbCrLf & String.Join(vbCrLf, lineas)
    End Function

    ''' <summary>Avisa si falta espacio y pregunta si ubicar igual. True = continuar.</summary>
    Public Function ConfirmarCapacidad(nuevos As Dictionary(Of Integer, Integer)) As Boolean
        Dim aviso As String
        Try
            aviso = AvisoCapacidad(nuevos)
        Catch
            Return True   ' si no se puede calcular, no se frena el trabajo
        End Try
        If aviso Is Nothing Then Return True
        Return MessageBox.Show(aviso & vbCrLf & vbCrLf & "¿Ubicar de todos modos?", "Cámara llena",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                               MessageBoxDefaultButton.Button2) = DialogResult.Yes
    End Function

    ''' <summary>Cuenta cuántas filas de una grilla van a cada ubicación (columna de combo).</summary>
    Public Function ContarPorUbicacion(grilla As DataGridView, columna As String) As Dictionary(Of Integer, Integer)
        Dim d As New Dictionary(Of Integer, Integer)
        For Each row As DataGridViewRow In grilla.Rows
            If row.IsNewRow Then Continue For
            Dim v = row.Cells(columna).Value
            If v Is Nothing OrElse IsDBNull(v) Then Continue For
            Dim id = Convert.ToInt32(v)
            d(id) = If(d.ContainsKey(id), d(id), 0) + 1
        Next
        Return d
    End Function

End Module
