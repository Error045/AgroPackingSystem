<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ucDespachoValidacion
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
        Me.Label1 = New System.Windows.Forms.Label()
        Me.dgvDisponibles = New System.Windows.Forms.DataGridView()
        Me.dgvContenedores = New System.Windows.Forms.DataGridView()
        Me.btnProcederPesaje = New System.Windows.Forms.Button()
        Me.txtBusqueda = New System.Windows.Forms.TextBox()
        Me.lblContenedor = New System.Windows.Forms.Label()
        Me.ComboBox1 = New System.Windows.Forms.ComboBox()
        CType(Me.dgvDisponibles, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvContenedores, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label1.Location = New System.Drawing.Point(61, 43)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(315, 24)
        Me.Label1.TabIndex = 23
        Me.Label1.Text = "VALIDAR BINES PARA DESPACHO"
        '
        'dgvDisponibles
        '
        Me.dgvDisponibles.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvDisponibles.Location = New System.Drawing.Point(65, 372)
        Me.dgvDisponibles.Name = "dgvDisponibles"
        Me.dgvDisponibles.RowHeadersWidth = 51
        Me.dgvDisponibles.RowTemplate.Height = 24
        Me.dgvDisponibles.Size = New System.Drawing.Size(775, 152)
        Me.dgvDisponibles.TabIndex = 22
        '
        'dgvContenedores
        '
        Me.dgvContenedores.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvContenedores.Location = New System.Drawing.Point(65, 171)
        Me.dgvContenedores.Name = "dgvContenedores"
        Me.dgvContenedores.RowHeadersWidth = 51
        Me.dgvContenedores.RowTemplate.Height = 24
        Me.dgvContenedores.Size = New System.Drawing.Size(775, 152)
        Me.dgvContenedores.TabIndex = 21
        '
        'btnProcederPesaje
        '
        Me.btnProcederPesaje.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnProcederPesaje.Location = New System.Drawing.Point(382, 548)
        Me.btnProcederPesaje.Name = "btnProcederPesaje"
        Me.btnProcederPesaje.Size = New System.Drawing.Size(155, 96)
        Me.btnProcederPesaje.TabIndex = 20
        Me.btnProcederPesaje.Text = "Pesaje"
        Me.btnProcederPesaje.UseVisualStyleBackColor = True
        '
        'txtBusqueda
        '
        Me.txtBusqueda.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtBusqueda.Location = New System.Drawing.Point(181, 93)
        Me.txtBusqueda.Name = "txtBusqueda"
        Me.txtBusqueda.Size = New System.Drawing.Size(257, 32)
        Me.txtBusqueda.TabIndex = 19
        '
        'lblContenedor
        '
        Me.lblContenedor.AutoSize = True
        Me.lblContenedor.Font = New System.Drawing.Font("Microsoft Sans Serif", 12.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblContenedor.Location = New System.Drawing.Point(61, 100)
        Me.lblContenedor.Name = "lblContenedor"
        Me.lblContenedor.Size = New System.Drawing.Size(88, 20)
        Me.lblContenedor.TabIndex = 18
        Me.lblContenedor.Text = "N° PALLET"
        '
        'ComboBox1
        '
        Me.ComboBox1.Font = New System.Drawing.Font("Microsoft Sans Serif", 24.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.ComboBox1.FormattingEnabled = True
        Me.ComboBox1.Location = New System.Drawing.Point(487, 93)
        Me.ComboBox1.Name = "ComboBox1"
        Me.ComboBox1.Size = New System.Drawing.Size(325, 45)
        Me.ComboBox1.TabIndex = 24
        '
        'ucDespachoValidacion
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.ComboBox1)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.dgvDisponibles)
        Me.Controls.Add(Me.dgvContenedores)
        Me.Controls.Add(Me.btnProcederPesaje)
        Me.Controls.Add(Me.txtBusqueda)
        Me.Controls.Add(Me.lblContenedor)
        Me.Name = "ucDespachoValidacion"
        Me.Size = New System.Drawing.Size(1200, 900)
        CType(Me.dgvDisponibles, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvContenedores, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As Label
    Friend WithEvents dgvDisponibles As DataGridView
    Friend WithEvents dgvContenedores As DataGridView
    Friend WithEvents btnProcederPesaje As Button
    Friend WithEvents txtBusqueda As TextBox
    Friend WithEvents lblContenedor As Label
    Friend WithEvents ComboBox1 As ComboBox
End Class
