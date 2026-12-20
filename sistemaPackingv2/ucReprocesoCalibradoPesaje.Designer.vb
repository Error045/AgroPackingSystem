<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucReprocesoCalibradoPesaje
    Inherits System.Windows.Forms.UserControl

    'UserControl reemplaza a Dispose para limpiar la lista de componentes.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Requerido por el Diseñador de Windows Forms
    Private components As System.ComponentModel.IContainer

    'NOTA: el Diseñador de Windows Forms necesita el siguiente procedimiento
    'Se puede modificar usando el Diseñador de Windows Forms.  
    'No lo modifique con el editor de código.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.UcUbicacion1 = New sistemaPackingv2.ucUbicacion()
        Me.pnlContenedorPesaje = New System.Windows.Forms.Panel()
        Me.UcPesaje1 = New sistemaPackingv2.ucPesaje()
        Me.pnlContenedorPesaje.SuspendLayout()
        Me.SuspendLayout()
        '
        'UcUbicacion1
        '
        Me.UcUbicacion1.BackColor = System.Drawing.SystemColors.Highlight
        Me.UcUbicacion1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.UcUbicacion1.Location = New System.Drawing.Point(0, 0)
        Me.UcUbicacion1.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.UcUbicacion1.Name = "UcUbicacion1"
        Me.UcUbicacion1.Size = New System.Drawing.Size(900, 731)
        Me.UcUbicacion1.TabIndex = 0
        '
        'pnlContenedorPesaje
        '
        Me.pnlContenedorPesaje.Controls.Add(Me.UcPesaje1)
        Me.pnlContenedorPesaje.Dock = System.Windows.Forms.DockStyle.Fill
        Me.pnlContenedorPesaje.Location = New System.Drawing.Point(0, 0)
        Me.pnlContenedorPesaje.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.pnlContenedorPesaje.Name = "pnlContenedorPesaje"
        Me.pnlContenedorPesaje.Size = New System.Drawing.Size(900, 731)
        Me.pnlContenedorPesaje.TabIndex = 1
        '
        'UcPesaje1
        '
        Me.UcPesaje1.DatosActuales = Nothing
        Me.UcPesaje1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.UcPesaje1.IdContenedorSeleccionado = 0
        Me.UcPesaje1.Location = New System.Drawing.Point(0, 0)
        Me.UcPesaje1.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.UcPesaje1.Name = "UcPesaje1"
        Me.UcPesaje1.Peso = "0,0"
        Me.UcPesaje1.PesoAcumuladoAnterior = 0R
        Me.UcPesaje1.PesoAcumuladoBinesAnteriores = 0R
        Me.UcPesaje1.Size = New System.Drawing.Size(900, 731)
        Me.UcPesaje1.TabIndex = 0
        Me.UcPesaje1.TaraSeleccionada = 0R
        Me.UcPesaje1.Titulo = "Contenedor #1"
        '
        'ucReprocesoCalibradoPesaje
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.pnlContenedorPesaje)
        Me.Controls.Add(Me.UcUbicacion1)
        Me.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.Name = "ucReprocesoCalibradoPesaje"
        Me.Size = New System.Drawing.Size(900, 731)
        Me.pnlContenedorPesaje.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents UcUbicacion1 As ucUbicacion
    Friend WithEvents pnlContenedorPesaje As Panel
    Friend WithEvents UcPesaje1 As ucPesaje
End Class
