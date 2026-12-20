Public Module Datos

    ' Usa la conexión común del sistema (ConexionBD), para que todas las
    ' pestañas de Totales lean la misma base de datos.
    Public Function ObtenerTarjetasCalibres() As DataTable
        ' La consulta que optimizamos con los nombres "_Totales" y porcentajes
        Return ObtenerDatos("SELECT * FROM vw_tarjetas_calibres")
    End Function

End Module
