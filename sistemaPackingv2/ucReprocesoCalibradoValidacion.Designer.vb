<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ucReprocesoCalibradoValidacion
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
        Me.dgvDisponibles = New System.Windows.Forms.DataGridView()
        Me.dgvContenedores = New System.Windows.Forms.DataGridView()
        Me.txtBusqueda = New System.Windows.Forms.TextBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.btnProcederPesaje = New System.Windows.Forms.Button()
        CType(Me.dgvDisponibles, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvContenedores, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'dgvDisponibles
        '
        Me.dgvDisponibles.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvDisponibles.Location = New System.Drawing.Point(59, 416)
        Me.dgvDisponibles.Name = "dgvDisponibles"
        Me.dgvDisponibles.RowHeadersWidth = 51
        Me.dgvDisponibles.RowTemplate.Height = 24
        Me.dgvDisponibles.Size = New System.Drawing.Size(860, 335)
        Me.dgvDisponibles.TabIndex = 0
        '
        'dgvContenedores
        '
        Me.dgvContenedores.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvContenedores.Location = New System.Drawing.Point(59, 162)
        Me.dgvContenedores.Name = "dgvContenedores"
        Me.dgvContenedores.RowHeadersWidth = 51
        Me.dgvContenedores.RowTemplate.Height = 24
        Me.dgvContenedores.Size = New System.Drawing.Size(859, 206)
        Me.dgvContenedores.TabIndex = 1
        '
        'txtBusqueda
        '
        Me.txtBusqueda.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtBusqueda.Location = New System.Drawing.Point(257, 99)
        Me.txtBusqueda.Name = "txtBusqueda"
        Me.txtBusqueda.Size = New System.Drawing.Size(409, 38)
        Me.txtBusqueda.TabIndex = 2
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label1.Location = New System.Drawing.Point(96, 99)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(92, 29)
        Me.Label1.TabIndex = 3
        Me.Label1.Text = "Código"
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label2.Location = New System.Drawing.Point(360, 35)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(377, 32)
        Me.Label2.TabIndex = 4
        Me.Label2.Text = "VALIDACIÓN  REPROCESO"
        '
        'btnProcederPesaje
        '
        Me.btnProcederPesaje.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnProcederPesaje.Location = New System.Drawing.Point(335, 783)
        Me.btnProcederPesaje.Name = "btnProcederPesaje"
        Me.btnProcederPesaje.Size = New System.Drawing.Size(240, 74)
        Me.btnProcederPesaje.TabIndex = 5
        Me.btnProcederPesaje.Text = "VALIDAR"
        Me.btnProcederPesaje.UseVisualStyleBackColor = True
        '
        'ucReprocesoCalibradoValidacion
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(8.0!, 16.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.btnProcederPesaje)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Label1)
        Me.Controls.Add(Me.txtBusqueda)
        Me.Controls.Add(Me.dgvContenedores)
        Me.Controls.Add(Me.dgvDisponibles)
        Me.Name = "ucReprocesoCalibradoValidacion"
        Me.Size = New System.Drawing.Size(1200, 900)
        CType(Me.dgvDisponibles, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvContenedores, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents dgvDisponibles As DataGridView
    Friend WithEvents dgvContenedores As DataGridView
    Friend WithEvents txtBusqueda As TextBox
    Friend WithEvents Label1 As Label
    Friend WithEvents Label2 As Label
    Friend WithEvents btnProcederPesaje As Button
End Class
