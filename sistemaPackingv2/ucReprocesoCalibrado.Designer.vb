<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class ucReprocesoCalibrado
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
        Me.btnCancelar = New System.Windows.Forms.Button()
        Me.btnActualizar = New System.Windows.Forms.Button()
        Me.lblTituloEstado = New System.Windows.Forms.Label()
        Me.dgvRegistros = New System.Windows.Forms.DataGridView()
        Me.cmbProceso = New System.Windows.Forms.ComboBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.cmbCalibre = New System.Windows.Forms.ComboBox()
        Me.btnRegistrar = New System.Windows.Forms.Button()
        Me.lblNumProceso = New System.Windows.Forms.Label()
        Me.lblTitulo = New System.Windows.Forms.Label()
        Me.cmbVariedad = New System.Windows.Forms.ComboBox()
        Me.cmbProducto = New System.Windows.Forms.ComboBox()
        Me.lblVariedad = New System.Windows.Forms.Label()
        Me.lblProducto = New System.Windows.Forms.Label()
        CType(Me.dgvRegistros, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'btnCancelar
        '
        Me.btnCancelar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnCancelar.Location = New System.Drawing.Point(67, 553)
        Me.btnCancelar.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.btnCancelar.Name = "btnCancelar"
        Me.btnCancelar.Size = New System.Drawing.Size(157, 72)
        Me.btnCancelar.TabIndex = 28
        Me.btnCancelar.Text = "Cancelar"
        Me.btnCancelar.UseVisualStyleBackColor = True
        '
        'btnActualizar
        '
        Me.btnActualizar.BackColor = System.Drawing.Color.FromArgb(CType(CType(255, Byte), Integer), CType(CType(192, Byte), Integer), CType(CType(128, Byte), Integer))
        Me.btnActualizar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnActualizar.Location = New System.Drawing.Point(67, 454)
        Me.btnActualizar.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.btnActualizar.Name = "btnActualizar"
        Me.btnActualizar.Size = New System.Drawing.Size(157, 72)
        Me.btnActualizar.TabIndex = 27
        Me.btnActualizar.Text = "Actualizar"
        Me.btnActualizar.UseVisualStyleBackColor = False
        '
        'lblTituloEstado
        '
        Me.lblTituloEstado.AutoSize = True
        Me.lblTituloEstado.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTituloEstado.Location = New System.Drawing.Point(38, 318)
        Me.lblTituloEstado.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblTituloEstado.Name = "lblTituloEstado"
        Me.lblTituloEstado.Size = New System.Drawing.Size(68, 24)
        Me.lblTituloEstado.TabIndex = 26
        Me.lblTituloEstado.Text = "Estado"
        '
        'dgvRegistros
        '
        Me.dgvRegistros.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvRegistros.Location = New System.Drawing.Point(304, 125)
        Me.dgvRegistros.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.dgvRegistros.Name = "dgvRegistros"
        Me.dgvRegistros.RowHeadersWidth = 51
        Me.dgvRegistros.RowTemplate.Height = 24
        Me.dgvRegistros.Size = New System.Drawing.Size(442, 516)
        Me.dgvRegistros.TabIndex = 25
        '
        'cmbProceso
        '
        Me.cmbProceso.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbProceso.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbProceso.FormattingEnabled = True
        Me.cmbProceso.Location = New System.Drawing.Point(156, 75)
        Me.cmbProceso.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.cmbProceso.Name = "cmbProceso"
        Me.cmbProceso.Size = New System.Drawing.Size(337, 34)
        Me.cmbProceso.TabIndex = 24
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label1.Location = New System.Drawing.Point(15, 270)
        Me.Label1.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(90, 24)
        Me.Label1.TabIndex = 23
        Me.Label1.Text = "Categoría"
        '
        'cmbCalibre
        '
        Me.cmbCalibre.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbCalibre.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbCalibre.FormattingEnabled = True
        Me.cmbCalibre.Location = New System.Drawing.Point(108, 262)
        Me.cmbCalibre.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.cmbCalibre.Name = "cmbCalibre"
        Me.cmbCalibre.Size = New System.Drawing.Size(180, 34)
        Me.cmbCalibre.TabIndex = 22
        '
        'btnRegistrar
        '
        Me.btnRegistrar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnRegistrar.Location = New System.Drawing.Point(67, 364)
        Me.btnRegistrar.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.btnRegistrar.Name = "btnRegistrar"
        Me.btnRegistrar.Size = New System.Drawing.Size(157, 72)
        Me.btnRegistrar.TabIndex = 21
        Me.btnRegistrar.Text = "Registrar"
        Me.btnRegistrar.UseVisualStyleBackColor = True
        '
        'lblNumProceso
        '
        Me.lblNumProceso.AutoSize = True
        Me.lblNumProceso.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblNumProceso.Location = New System.Drawing.Point(21, 77)
        Me.lblNumProceso.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblNumProceso.Name = "lblNumProceso"
        Me.lblNumProceso.Size = New System.Drawing.Size(129, 26)
        Me.lblNumProceso.TabIndex = 20
        Me.lblNumProceso.Text = "N°  Proceso"
        '
        'lblTitulo
        '
        Me.lblTitulo.AutoSize = True
        Me.lblTitulo.Font = New System.Drawing.Font("Microsoft Sans Serif", 18.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTitulo.Location = New System.Drawing.Point(181, 36)
        Me.lblTitulo.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblTitulo.Name = "lblTitulo"
        Me.lblTitulo.Size = New System.Drawing.Size(341, 29)
        Me.lblTitulo.TabIndex = 19
        Me.lblTitulo.Text = "Nuevo Contenedor Reproceso"
        '
        'cmbVariedad
        '
        Me.cmbVariedad.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbVariedad.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbVariedad.FormattingEnabled = True
        Me.cmbVariedad.Location = New System.Drawing.Point(108, 188)
        Me.cmbVariedad.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.cmbVariedad.Name = "cmbVariedad"
        Me.cmbVariedad.Size = New System.Drawing.Size(180, 34)
        Me.cmbVariedad.TabIndex = 18
        '
        'cmbProducto
        '
        Me.cmbProducto.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbProducto.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbProducto.FormattingEnabled = True
        Me.cmbProducto.Location = New System.Drawing.Point(108, 133)
        Me.cmbProducto.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.cmbProducto.Name = "cmbProducto"
        Me.cmbProducto.Size = New System.Drawing.Size(180, 34)
        Me.cmbProducto.TabIndex = 17
        '
        'lblVariedad
        '
        Me.lblVariedad.AutoSize = True
        Me.lblVariedad.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblVariedad.Location = New System.Drawing.Point(21, 197)
        Me.lblVariedad.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblVariedad.Name = "lblVariedad"
        Me.lblVariedad.Size = New System.Drawing.Size(86, 24)
        Me.lblVariedad.TabIndex = 16
        Me.lblVariedad.Text = "Variedad"
        '
        'lblProducto
        '
        Me.lblProducto.AutoSize = True
        Me.lblProducto.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblProducto.Location = New System.Drawing.Point(21, 133)
        Me.lblProducto.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblProducto.Name = "lblProducto"
        Me.lblProducto.Size = New System.Drawing.Size(86, 24)
        Me.lblProducto.TabIndex = 15
        Me.lblProducto.Text = "Producto"
        '
        'ucReprocesoCalibrado
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.btnCancelar)
        Me.Controls.Add(Me.btnActualizar)
        Me.Controls.Add(Me.lblTituloEstado)
        Me.Controls.Add(Me.dgvRegistros)
        Me.Controls.Add(Me.cmbProceso)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.cmbCalibre)
        Me.Controls.Add(Me.btnRegistrar)
        Me.Controls.Add(Me.lblNumProceso)
        Me.Controls.Add(Me.lblTitulo)
        Me.Controls.Add(Me.cmbVariedad)
        Me.Controls.Add(Me.cmbProducto)
        Me.Controls.Add(Me.lblVariedad)
        Me.Controls.Add(Me.lblProducto)
        Me.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.Name = "ucReprocesoCalibrado"
        Me.Size = New System.Drawing.Size(900, 731)
        CType(Me.dgvRegistros, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents btnCancelar As Button
    Friend WithEvents btnActualizar As Button
    Friend WithEvents lblTituloEstado As Label
    Friend WithEvents dgvRegistros As DataGridView
    Friend WithEvents cmbProceso As ComboBox
    Friend WithEvents Label1 As Label
    Friend WithEvents cmbCalibre As ComboBox
    Friend WithEvents btnRegistrar As Button
    Friend WithEvents lblNumProceso As Label
    Friend WithEvents lblTitulo As Label
    Friend WithEvents cmbVariedad As ComboBox
    Friend WithEvents cmbProducto As ComboBox
    Friend WithEvents lblVariedad As Label
    Friend WithEvents lblProducto As Label
End Class
