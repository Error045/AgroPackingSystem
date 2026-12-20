Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Xml.Linq
Imports MySql.Data.MySqlClient

''' <summary>
''' Datos de conexión a MySQL que se editan desde Configuración.
''' Se guardan en %ProgramData%\sistemaPackingv2\conexion.xml (uno por PC, sirve
''' para todos los usuarios de Windows). La contraseña va cifrada con DPAPI de
''' Windows (ámbito de la máquina): el archivo copiado a otro PC no se puede leer.
''' </summary>
Public Class ConfigConexion

    Public Property Servidor As String = "localhost"
    Public Property Puerto As Integer = 3306
    Public Property BaseDatos As String = "systempacking"
    Public Property Usuario As String = "admin"
    Public Property Password As String = ""

    ' Opciones fijas que el sistema necesita en todas las conexiones
    Private Const OpcionesFijas As String =
        "Allow Zero Datetime=True;Convert Zero Datetime=True;AllowUserVariables=True;AllowBatch=True;"

    Private Shared ReadOnly Entropia As Byte() = Encoding.UTF8.GetBytes("sistemaPackingv2.conexion")

    Public Shared ReadOnly Property RutaArchivo As String
        Get
            Return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "sistemaPackingv2", "conexion.xml")
        End Get
    End Property

    Public Shared ReadOnly Property ExisteArchivo As Boolean
        Get
            Return File.Exists(RutaArchivo)
        End Get
    End Property

    Public Function CadenaConexion() As String
        Dim b As New MySqlConnectionStringBuilder(OpcionesFijas) With {
            .Server = Servidor,
            .Port = CUInt(Puerto),
            .Database = BaseDatos,
            .UserID = Usuario,
            .Password = Password
        }
        Return b.ConnectionString
    End Function

    ''' <summary>Lee el archivo; si no existe o está dañado, devuelve los valores por defecto.</summary>
    Public Shared Function Cargar() As ConfigConexion
        Dim cfg As New ConfigConexion()
        If Not ExisteArchivo Then Return cfg
        Try
            Dim x = XElement.Load(RutaArchivo)
            cfg.Servidor = If(CStr(x.Element("Servidor")), cfg.Servidor)
            Dim p As Integer
            If Integer.TryParse(CStr(x.Element("Puerto")), p) AndAlso p > 0 Then cfg.Puerto = p
            cfg.BaseDatos = If(CStr(x.Element("BaseDatos")), cfg.BaseDatos)
            cfg.Usuario = If(CStr(x.Element("Usuario")), cfg.Usuario)
            cfg.Password = Descifrar(CStr(x.Element("Password")))
        Catch
            ' Archivo ilegible: se usan los valores por defecto y se corrige desde Configuración
        End Try
        Return cfg
    End Function

    Public Sub Guardar()
        Directory.CreateDirectory(Path.GetDirectoryName(RutaArchivo))
        Dim x As New XElement("Conexion",
            New XElement("Servidor", Servidor),
            New XElement("Puerto", Puerto),
            New XElement("BaseDatos", BaseDatos),
            New XElement("Usuario", Usuario),
            New XElement("Password", Cifrar(Password)))
        x.Save(RutaArchivo)
    End Sub

    ''' <summary>Intenta abrir una conexión con estos datos. Devuelve Nothing si funciona, o el mensaje de error.</summary>
    Public Function Probar() As String
        Try
            Dim b As New MySqlConnectionStringBuilder(CadenaConexion()) With {.ConnectionTimeout = 5}
            Using cn As New MySqlConnection(b.ConnectionString)
                cn.Open()
            End Using
            Return Nothing
        Catch ex As Exception
            Return ex.Message
        End Try
    End Function

    Private Shared Function Cifrar(texto As String) As String
        If String.IsNullOrEmpty(texto) Then Return ""
        Dim datos = ProtectedData.Protect(Encoding.UTF8.GetBytes(texto), Entropia, DataProtectionScope.LocalMachine)
        Return Convert.ToBase64String(datos)
    End Function

    Private Shared Function Descifrar(base64 As String) As String
        If String.IsNullOrEmpty(base64) Then Return ""
        Dim datos = ProtectedData.Unprotect(Convert.FromBase64String(base64), Entropia, DataProtectionScope.LocalMachine)
        Return Encoding.UTF8.GetString(datos)
    End Function

End Class
