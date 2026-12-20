Imports MySql.Data.MySqlClient


Module ConexionBD

    ' Los datos de conexión (servidor, base, usuario, contraseña) ya no van en el código:
    ' se editan en Configuración > Base de datos y se guardan cifrados (ver ConfigConexion.vb).
    Public conexion As New MySqlConnection(ConfigConexion.Cargar().CadenaConexion())

    ''' <summary>Cambia la conexión global por una con los datos nuevos, sin reiniciar el programa.</summary>
    Public Sub AplicarConfiguracion(cfg As ConfigConexion)
        Dim anterior = conexion
        conexion = New MySqlConnection(cfg.CadenaConexion())
        Try
            If anterior.State <> ConnectionState.Closed Then anterior.Close()
            anterior.Dispose()
        Catch
        End Try
    End Sub

    Public Sub Abrir()
        If conexion.State = ConnectionState.Closed Then conexion.Open()
    End Sub

    Public Sub Cerrar()
        If conexion.State = ConnectionState.Open Then conexion.Close()
    End Sub

    ' --- AGREGA ESTA FUNCIÓN PARA LOS COMBOBOX ---
    Public Function ObtenerDatos(sql As String, Optional parametros As MySqlParameter() = Nothing) As DataTable
        Dim dt As New DataTable()
        Try
            Abrir()
            Using cmd As New MySqlCommand(sql, conexion)
                If parametros IsNot Nothing Then cmd.Parameters.AddRange(parametros)
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        Catch ex As Exception
            MsgBox("Error: " & ex.Message)
        Finally
            Cerrar()
        End Try
        Return dt
    End Function

    Public Sub EjecutarComando(ByVal sql As String, Optional ByVal parametros As MySqlParameter() = Nothing)
        Try
            Abrir()
            Using cmd As New MySqlCommand(sql, conexion)
                If parametros IsNot Nothing Then
                    cmd.Parameters.AddRange(parametros)
                End If
                cmd.ExecuteNonQuery()
            End Using
        Catch ex As MySqlException
            Throw New Exception("Error al ejecutar operación: " & ex.Message)
        Finally
            Cerrar()
        End Try
    End Sub

    Public Function EjecutarEscalar(ByVal sql As String, Optional ByVal parametros As MySqlParameter() = Nothing) As Object
        Dim resultado As Object = Nothing
        Try
            Using cmd As New MySqlCommand(sql, conexion) ' "Me.conexion" es tu objeto MySqlConnection
                ' Si hay parámetros, los agregamos al comando
                If parametros IsNot Nothing Then
                    cmd.Parameters.AddRange(parametros)
                End If


                resultado = cmd.ExecuteScalar()
            End Using
        Catch ex As MySqlException
            Throw New Exception("Error de base de datos: " & ex.Message)
        End Try
        Return resultado
    End Function

End Module
