<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ucReprocesoEstado
    Inherits System.Windows.Forms.UserControl

    'UserControl reemplaza a Dispose para limpiar la lista de componentes.
    <System.Diagnostics.DebuggerNonUserCode()> _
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
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.btnEliminar = New System.Windows.Forms.Button()
        Me.ucEditar = New System.Windows.Forms.Button()
        Me.btnVer = New System.Windows.Forms.Button()
        Me.btnTerminarProceso = New System.Windows.Forms.Button()
        Me.lbTituloRecepcion = New System.Windows.Forms.Label()
        Me.lblIdProceso = New System.Windows.Forms.Label()
        Me.lblCodigo = New System.Windows.Forms.Label()
        Me.btnCancelar = New System.Windows.Forms.Button()
        Me.btnSiguiente = New System.Windows.Forms.Button()
        Me.cmbProcesoEstado = New System.Windows.Forms.ComboBox()
        Me.lblNumRecepcion = New System.Windows.Forms.Label()
        Me.SuspendLayout()
        '
        'btnEliminar
        '
        Me.btnEliminar.BackColor = System.Drawing.Color.Tomato
        Me.btnEliminar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnEliminar.ForeColor = System.Drawing.Color.Black
        Me.btnEliminar.Location = New System.Drawing.Point(796, 149)
        Me.btnEliminar.Name = "btnEliminar"
        Me.btnEliminar.Size = New System.Drawing.Size(78, 58)
        Me.btnEliminar.TabIndex = 37
        Me.btnEliminar.Text = "Eli"
        Me.btnEliminar.UseVisualStyleBackColor = False
        '
        'ucEditar
        '
        Me.ucEditar.BackColor = System.Drawing.Color.PeachPuff
        Me.ucEditar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ucEditar.ForeColor = System.Drawing.Color.Black
        Me.ucEditar.Location = New System.Drawing.Point(698, 149)
        Me.ucEditar.Name = "ucEditar"
        Me.ucEditar.Size = New System.Drawing.Size(78, 58)
        Me.ucEditar.TabIndex = 36
        Me.ucEditar.Text = "Edit"
        Me.ucEditar.UseVisualStyleBackColor = False
        '
        'btnVer
        '
        Me.btnVer.BackColor = System.Drawing.SystemColors.ButtonShadow
        Me.btnVer.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnVer.Location = New System.Drawing.Point(601, 149)
        Me.btnVer.Name = "btnVer"
        Me.btnVer.Size = New System.Drawing.Size(78, 58)
        Me.btnVer.TabIndex = 35
        Me.btnVer.Text = "Ver"
        Me.btnVer.UseVisualStyleBackColor = False
        '
        'btnTerminarProceso
        '
        Me.btnTerminarProceso.BackColor = System.Drawing.Color.Red
        Me.btnTerminarProceso.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnTerminarProceso.ForeColor = System.Drawing.SystemColors.ControlLight
        Me.btnTerminarProceso.Location = New System.Drawing.Point(229, 474)
        Me.btnTerminarProceso.Name = "btnTerminarProceso"
        Me.btnTerminarProceso.Size = New System.Drawing.Size(188, 94)
        Me.btnTerminarProceso.TabIndex = 34
        Me.btnTerminarProceso.Text = "TERMINAR PROCESO"
        Me.btnTerminarProceso.UseVisualStyleBackColor = False
        '
        'lbTituloRecepcion
        '
        Me.lbTituloRecepcion.AutoSize = True
        Me.lbTituloRecepcion.Font = New System.Drawing.Font("Microsoft Sans Serif", 22.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lbTituloRecepcion.Location = New System.Drawing.Point(189, 27)
        Me.lbTituloRecepcion.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.lbTituloRecepcion.Name = "lbTituloRecepcion"
        Me.lbTituloRecepcion.Size = New System.Drawing.Size(494, 42)
        Me.lbTituloRecepcion.TabIndex = 33
        Me.lbTituloRecepcion.Text = "Ingresar Proceso Reproceso"
        '
        'lblIdProceso
        '
        Me.lblIdProceso.AutoSize = True
        Me.lblIdProceso.Font = New System.Drawing.Font("Microsoft Sans Serif", 18.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblIdProceso.Location = New System.Drawing.Point(289, 240)
        Me.lblIdProceso.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.lblIdProceso.Name = "lblIdProceso"
        Me.lblIdProceso.Size = New System.Drawing.Size(120, 36)
        Me.lblIdProceso.TabIndex = 32
        Me.lblIdProceso.Text = "Número"
        '
        'lblCodigo
        '
        Me.lblCodigo.AutoSize = True
        Me.lblCodigo.Font = New System.Drawing.Font("Microsoft Sans Serif", 18.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblCodigo.Location = New System.Drawing.Point(28, 240)
        Me.lblCodigo.Margin = New System.Windows.Forms.Padding(4, 0, 4, 0)
        Me.lblCodigo.Name = "lblCodigo"
        Me.lblCodigo.Size = New System.Drawing.Size(167, 36)
        Me.lblCodigo.TabIndex = 31
        Me.lblCodigo.Text = "N° Proceso"
        '
        'btnCancelar
        '
        Me.btnCancelar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCancelar.Location = New System.Drawing.Point(113, 355)
        Me.btnCancelar.Margin = New System.Windows.Forms.Padding(3, 2, 3, 2)
        Me.btnCancelar.Name = "btnCancelar"
        Me.btnCancelar.Size = New System.Drawing.Size(179, 73)
        Me.btnCancelar.TabIndex = 30
        Me.btnCancelar.Text = "Cancelar"
        Me.btnCancelar.UseVisualStyleBackColor = True
        '
        'btnSiguiente
        '
        Me.btnSiguiente.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnSiguiente.Location = New System.Drawing.Point(331, 355)
        Me.btnSiguiente.Margin = New System.Windows.Forms.Padding(3, 2, 3, 2)
        Me.btnSiguiente.Name = "btnSiguiente"
        Me.btnSiguiente.Size = New System.Drawing.Size(179, 73)
        Me.btnSiguiente.TabIndex = 29
        Me.btnSiguiente.Text = "Siguiente"
        Me.btnSiguiente.UseVisualStyleBackColor = True
        '
        'cmbProcesoEstado
        '
        Me.cmbProcesoEstado.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed
        Me.cmbProcesoEstado.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbProcesoEstado.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbProcesoEstado.FormattingEnabled = True
        Me.cmbProcesoEstado.ItemHeight = 40
        Me.cmbProcesoEstado.Location = New System.Drawing.Point(196, 149)
        Me.cmbProcesoEstado.Margin = New System.Windows.Forms.Padding(3, 2, 3, 2)
        Me.cmbProcesoEstado.MaxDropDownItems = 6
        Me.cmbProcesoEstado.Name = "cmbProcesoEstado"
        Me.cmbProcesoEstado.Size = New System.Drawing.Size(348, 46)
        Me.cmbProcesoEstado.TabIndex = 28
        '
        'lblNumRecepcion
        '
        Me.lblNumRecepcion.AutoSize = True
        Me.lblNumRecepcion.Font = New System.Drawing.Font("Microsoft Sans Serif", 18.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblNumRecepcion.Location = New System.Drawing.Point(28, 149)
        Me.lblNumRecepcion.Name = "lblNumRecepcion"
        Me.lblNumRecepcion.Size = New System.Drawing.Size(120, 36)
        Me.lblNumRecepcion.TabIndex = 27
        Me.lblNumRecepcion.Text = "Nombre"
        '
        'ucReprocesoEstado
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(8.0!, 16.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.btnEliminar)
        Me.Controls.Add(Me.ucEditar)
        Me.Controls.Add(Me.btnVer)
        Me.Controls.Add(Me.btnTerminarProceso)
        Me.Controls.Add(Me.lbTituloRecepcion)
        Me.Controls.Add(Me.lblIdProceso)
        Me.Controls.Add(Me.lblCodigo)
        Me.Controls.Add(Me.btnCancelar)
        Me.Controls.Add(Me.btnSiguiente)
        Me.Controls.Add(Me.cmbProcesoEstado)
        Me.Controls.Add(Me.lblNumRecepcion)
        Me.Name = "ucReprocesoEstado"
        Me.Size = New System.Drawing.Size(1200, 900)
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents btnEliminar As Button
    Friend WithEvents ucEditar As Button
    Friend WithEvents btnVer As Button
    Friend WithEvents btnTerminarProceso As Button
    Friend WithEvents lbTituloRecepcion As Label
    Friend WithEvents lblIdProceso As Label
    Friend WithEvents lblCodigo As Label
    Friend WithEvents btnCancelar As Button
    Friend WithEvents btnSiguiente As Button
    Friend WithEvents cmbProcesoEstado As ComboBox
    Friend WithEvents lblNumRecepcion As Label
End Class
