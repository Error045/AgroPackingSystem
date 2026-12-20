' =====================================================================
' DESPLAZAMIENTO DEL MENÚ LATERAL ARRASTRANDO EL DEDO (o el mouse)
'
' Un filtro de mensajes mira los toques sobre pnlMenu y sus botones:
'  - Toque corto sin moverse: el botón funciona normal (Click).
'  - Si el dedo se mueve más de UmbralArrastre px en vertical, se considera
'    arrastre: el menú se desplaza y, al soltar, el botón NO se activa.
'    Para eso, mientras se arrastra, se le informa al botón que el puntero
'    está fuera de él; así no se dispara el Click al levantar el dedo.
' =====================================================================
Partial Class Form1
    Implements IMessageFilter

    Private Const WM_MOUSEMOVE As Integer = &H200
    Private Const WM_LBUTTONDOWN As Integer = &H201
    Private Const WM_LBUTTONUP As Integer = &H202
    Private Const MK_LBUTTON As Integer = &H1
    Private Const UmbralArrastre As Integer = 12

    ' Coordenadas (-30000, -30000): siempre fuera de cualquier botón
    Private Shared ReadOnly PuntoFuera As IntPtr = New IntPtr(HacerLParam(-30000, -30000))

    Private _menuPresionado As Boolean
    Private _menuArrastrando As Boolean
    Private _menuYInicial As Integer
    Private _menuScrollInicial As Integer

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        If Not Me.DesignMode Then Application.AddMessageFilter(Me)
    End Sub

    Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
        Application.RemoveMessageFilter(Me)
        MyBase.OnHandleDestroyed(e)
    End Sub

    Private Shared Function HacerLParam(x As Integer, y As Integer) As Integer
        Return (y << 16) Or (x And &HFFFF)
    End Function

    ' Y en coordenadas de pantalla, a partir del punto que trae el mensaje.
    ' (No depende de que el contenido se mueva bajo el dedo al desplazar.)
    Private Shared Function YPantalla(m As Message, ctrl As Control) As Integer
        Dim lp = m.LParam.ToInt64()
        Dim x = Con16Bits(CInt(lp And &HFFFF))
        Dim y = Con16Bits(CInt((lp >> 16) And &HFFFF))
        Return ctrl.PointToScreen(New Point(x, y)).Y
    End Function

    ' Interpreta 16 bits como número con signo (las coordenadas pueden ser negativas)
    Private Shared Function Con16Bits(v As Integer) As Integer
        Return If(v > &H7FFF, v - &H10000, v)
    End Function

    Private Function ControlDelMenu(hwnd As IntPtr) As Control
        Dim c = Control.FromHandle(hwnd)
        If c IsNot Nothing AndAlso (c Is pnlMenu OrElse pnlMenu.Contains(c)) Then Return c
        Return Nothing
    End Function

    Public Function PreFilterMessage(ByRef m As Message) As Boolean Implements IMessageFilter.PreFilterMessage
        If m.Msg <> WM_LBUTTONDOWN AndAlso m.Msg <> WM_MOUSEMOVE AndAlso m.Msg <> WM_LBUTTONUP Then Return False
        Dim ctrl = ControlDelMenu(m.HWnd)
        If ctrl Is Nothing Then Return False

        Select Case m.Msg
            Case WM_LBUTTONDOWN
                _menuPresionado = True
                _menuArrastrando = False
                _menuYInicial = YPantalla(m, ctrl)
                _menuScrollInicial = -pnlMenu.AutoScrollPosition.Y

            Case WM_MOUSEMOVE
                If Not _menuPresionado Then Return False
                If (m.WParam.ToInt64() And MK_LBUTTON) = 0 Then
                    _menuPresionado = False
                    _menuArrastrando = False
                    Return False
                End If

                Dim dy = YPantalla(m, ctrl) - _menuYInicial
                If Not _menuArrastrando AndAlso Math.Abs(dy) >= UmbralArrastre Then
                    _menuArrastrando = True
                End If
                If _menuArrastrando Then
                    pnlMenu.AutoScrollPosition = New Point(0, Math.Max(0, _menuScrollInicial - dy))
                    ' El botón cree que el puntero salió: se ve sin presionar y no hará Click
                    m.LParam = PuntoFuera
                End If

            Case WM_LBUTTONUP
                If _menuPresionado AndAlso _menuArrastrando Then m.LParam = PuntoFuera
                _menuPresionado = False
                _menuArrastrando = False
        End Select
        Return False   ' el mensaje siempre sigue su curso (solo se ajustan coordenadas)
    End Function

End Class
