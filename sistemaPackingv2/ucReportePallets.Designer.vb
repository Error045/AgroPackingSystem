<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ucReportePallets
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
        Me.pnlFiltros = New System.Windows.Forms.Panel()
        Me.lblVista = New System.Windows.Forms.Label()
        Me.lblTotales = New System.Windows.Forms.Label()
        Me.btnActualizar = New System.Windows.Forms.Button()
        Me.cmbCamaras = New System.Windows.Forms.ComboBox()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.dgvCamaras = New System.Windows.Forms.DataGridView()
        Me.lblDetalle = New System.Windows.Forms.Label()
        Me.dgvPallets = New System.Windows.Forms.DataGridView()
        Me.pnlFiltros.SuspendLayout()
        CType(Me.dgvCamaras, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.dgvPallets, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'pnlFiltros
        '
        Me.pnlFiltros.Controls.Add(Me.lblVista)
        Me.pnlFiltros.Controls.Add(Me.lblTotales)
        Me.pnlFiltros.Controls.Add(Me.btnActualizar)
        Me.pnlFiltros.Controls.Add(Me.cmbCamaras)
        Me.pnlFiltros.Controls.Add(Me.Label1)
        Me.pnlFiltros.Dock = System.Windows.Forms.DockStyle.Top
        Me.pnlFiltros.Location = New System.Drawing.Point(0, 0)
        Me.pnlFiltros.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.pnlFiltros.Name = "pnlFiltros"
        Me.pnlFiltros.Size = New System.Drawing.Size(900, 73)
        Me.pnlFiltros.TabIndex = 0
        '
        'lblVista
        '
        Me.lblVista.AutoSize = True
        Me.lblVista.Font = New System.Drawing.Font("Microsoft Sans Serif", 12.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblVista.Location = New System.Drawing.Point(525, 42)
        Me.lblVista.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblVista.Name = "lblVista"
        Me.lblVista.Size = New System.Drawing.Size(65, 20)
        Me.lblVista.TabIndex = 4
        Me.lblVista.Text = "En vista"
        '
        'lblTotales
        '
        Me.lblTotales.AutoSize = True
        Me.lblTotales.Font = New System.Drawing.Font("Microsoft Sans Serif", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblTotales.ForeColor = System.Drawing.Color.FromArgb(CType(CType(44, Byte), Integer), CType(CType(62, Byte), Integer), CType(CType(80, Byte), Integer))
        Me.lblTotales.Location = New System.Drawing.Point(525, 15)
        Me.lblTotales.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblTotales.Name = "lblTotales"
        Me.lblTotales.Size = New System.Drawing.Size(147, 20)
        Me.lblTotales.TabIndex = 3
        Me.lblTotales.Text = "Total en cámaras"
        '
        'btnActualizar
        '
        Me.btnActualizar.Font = New System.Drawing.Font("Microsoft Sans Serif", 12.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.btnActualizar.Location = New System.Drawing.Point(375, 20)
        Me.btnActualizar.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.btnActualizar.Name = "btnActualizar"
        Me.btnActualizar.Size = New System.Drawing.Size(120, 34)
        Me.btnActualizar.TabIndex = 2
        Me.btnActualizar.Text = "Actualizar"
        Me.btnActualizar.UseVisualStyleBackColor = True
        '
        'cmbCamaras
        '
        Me.cmbCamaras.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbCamaras.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmbCamaras.FormattingEnabled = True
        Me.cmbCamaras.Location = New System.Drawing.Point(162, 21)
        Me.cmbCamaras.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.cmbCamaras.Name = "cmbCamaras"
        Me.cmbCamaras.Size = New System.Drawing.Size(202, 34)
        Me.cmbCamaras.TabIndex = 1
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Font = New System.Drawing.Font("Microsoft Sans Serif", 16.2!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label1.Location = New System.Drawing.Point(12, 24)
        Me.Label1.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(151, 26)
        Me.Label1.TabIndex = 0
        Me.Label1.Text = "Filtrar Cámara"
        '
        'dgvCamaras
        '
        Me.dgvCamaras.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvCamaras.Dock = System.Windows.Forms.DockStyle.Top
        Me.dgvCamaras.Location = New System.Drawing.Point(0, 73)
        Me.dgvCamaras.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.dgvCamaras.Name = "dgvCamaras"
        Me.dgvCamaras.ReadOnly = True
        Me.dgvCamaras.RowHeadersWidth = 51
        Me.dgvCamaras.RowTemplate.Height = 24
        Me.dgvCamaras.Size = New System.Drawing.Size(900, 152)
        Me.dgvCamaras.TabIndex = 1
        '
        'lblDetalle
        '
        Me.lblDetalle.Dock = System.Windows.Forms.DockStyle.Top
        Me.lblDetalle.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblDetalle.Location = New System.Drawing.Point(0, 225)
        Me.lblDetalle.Margin = New System.Windows.Forms.Padding(2, 0, 2, 0)
        Me.lblDetalle.Name = "lblDetalle"
        Me.lblDetalle.Padding = New System.Windows.Forms.Padding(12, 0, 0, 0)
        Me.lblDetalle.Size = New System.Drawing.Size(900, 37)
        Me.lblDetalle.TabIndex = 2
        Me.lblDetalle.Text = "Detalle de pallets en cámara"
        Me.lblDetalle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'dgvPallets
        '
        Me.dgvPallets.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.dgvPallets.Dock = System.Windows.Forms.DockStyle.Fill
        Me.dgvPallets.Location = New System.Drawing.Point(0, 262)
        Me.dgvPallets.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.dgvPallets.Name = "dgvPallets"
        Me.dgvPallets.ReadOnly = True
        Me.dgvPallets.RowHeadersWidth = 51
        Me.dgvPallets.RowTemplate.Height = 24
        Me.dgvPallets.Size = New System.Drawing.Size(900, 388)
        Me.dgvPallets.TabIndex = 3
        '
        'ucReportePallets
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.dgvPallets)
        Me.Controls.Add(Me.lblDetalle)
        Me.Controls.Add(Me.dgvCamaras)
        Me.Controls.Add(Me.pnlFiltros)
        Me.Margin = New System.Windows.Forms.Padding(2, 2, 2, 2)
        Me.Name = "ucReportePallets"
        Me.Size = New System.Drawing.Size(900, 650)
        Me.pnlFiltros.ResumeLayout(False)
        Me.pnlFiltros.PerformLayout()
        CType(Me.dgvCamaras, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.dgvPallets, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents pnlFiltros As Panel
    Friend WithEvents lblVista As Label
    Friend WithEvents lblTotales As Label
    Friend WithEvents btnActualizar As Button
    Friend WithEvents cmbCamaras As ComboBox
    Friend WithEvents Label1 As Label
    Friend WithEvents dgvCamaras As DataGridView
    Friend WithEvents lblDetalle As Label
    Friend WithEvents dgvPallets As DataGridView
End Class
