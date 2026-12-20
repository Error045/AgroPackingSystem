<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class ucConfiguracion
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
		Me.tabsConfig = New System.Windows.Forms.TabControl()
		Me.tabBascula = New System.Windows.Forms.TabPage()
		Me.tabBD = New System.Windows.Forms.TabPage()
		Me.grpBD = New System.Windows.Forms.GroupBox()
		Me.cmbPuertos = New System.Windows.Forms.ComboBox()
		Me.cmbBaudios = New System.Windows.Forms.ComboBox()
		Me.lblPuertos = New System.Windows.Forms.Label()
		Me.lblBaudios = New System.Windows.Forms.Label()
		Me.btnProbar = New System.Windows.Forms.Button()
		Me.BackgroundWorker1 = New System.ComponentModel.BackgroundWorker()
		Me.lblEstadoPrueba = New System.Windows.Forms.Label()
		Me.lblPesoPrueba = New System.Windows.Forms.Label()
		Me.lblTramaOriginal = New System.Windows.Forms.Label()
		Me.btnGuardar = New System.Windows.Forms.Button()
		Me.lblServidor = New System.Windows.Forms.Label()
		Me.txtServidor = New System.Windows.Forms.TextBox()
		Me.lblPuertoBD = New System.Windows.Forms.Label()
		Me.txtPuerto = New System.Windows.Forms.TextBox()
		Me.lblBase = New System.Windows.Forms.Label()
		Me.txtBase = New System.Windows.Forms.TextBox()
		Me.lblUsuario = New System.Windows.Forms.Label()
		Me.txtUsuario = New System.Windows.Forms.TextBox()
		Me.lblClave = New System.Windows.Forms.Label()
		Me.txtClave = New System.Windows.Forms.TextBox()
		Me.btnEditarBD = New System.Windows.Forms.Button()
		Me.btnProbarBD = New System.Windows.Forms.Button()
		Me.btnGuardarBD = New System.Windows.Forms.Button()
		Me.lblEstadoBD = New System.Windows.Forms.Label()
		Me.tabsConfig.SuspendLayout()
		Me.tabBascula.SuspendLayout()
		Me.tabBD.SuspendLayout()
		Me.grpBD.SuspendLayout()
		Me.SuspendLayout()
		'
		'tabsConfig
		'
		Me.tabsConfig.Controls.Add(Me.tabBascula)
		Me.tabsConfig.Controls.Add(Me.tabBD)
		Me.tabsConfig.Dock = System.Windows.Forms.DockStyle.Fill
		Me.tabsConfig.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.tabsConfig.ItemSize = New System.Drawing.Size(240, 55)
		Me.tabsConfig.Location = New System.Drawing.Point(0, 0)
		Me.tabsConfig.Name = "tabsConfig"
		Me.tabsConfig.SelectedIndex = 0
		Me.tabsConfig.Size = New System.Drawing.Size(1600, 900)
		Me.tabsConfig.SizeMode = System.Windows.Forms.TabSizeMode.Fixed
		Me.tabsConfig.TabIndex = 0
		'
		'tabBascula
		'
		Me.tabBascula.Controls.Add(Me.btnGuardar)
		Me.tabBascula.Controls.Add(Me.lblTramaOriginal)
		Me.tabBascula.Controls.Add(Me.lblPesoPrueba)
		Me.tabBascula.Controls.Add(Me.lblEstadoPrueba)
		Me.tabBascula.Controls.Add(Me.btnProbar)
		Me.tabBascula.Controls.Add(Me.lblBaudios)
		Me.tabBascula.Controls.Add(Me.lblPuertos)
		Me.tabBascula.Controls.Add(Me.cmbBaudios)
		Me.tabBascula.Controls.Add(Me.cmbPuertos)
		Me.tabBascula.Location = New System.Drawing.Point(4, 59)
		Me.tabBascula.Name = "tabBascula"
		Me.tabBascula.Padding = New System.Windows.Forms.Padding(3)
		Me.tabBascula.Size = New System.Drawing.Size(1592, 837)
		Me.tabBascula.TabIndex = 0
		Me.tabBascula.Text = "Báscula"
		Me.tabBascula.UseVisualStyleBackColor = True
		'
		'tabBD
		'
		Me.tabBD.Controls.Add(Me.grpBD)
		Me.tabBD.Location = New System.Drawing.Point(4, 59)
		Me.tabBD.Name = "tabBD"
		Me.tabBD.Padding = New System.Windows.Forms.Padding(3)
		Me.tabBD.Size = New System.Drawing.Size(1592, 837)
		Me.tabBD.TabIndex = 1
		Me.tabBD.Text = "Base de datos"
		Me.tabBD.UseVisualStyleBackColor = True
		'
		'grpBD
		'
		Me.grpBD.Controls.Add(Me.lblEstadoBD)
		Me.grpBD.Controls.Add(Me.btnGuardarBD)
		Me.grpBD.Controls.Add(Me.btnProbarBD)
		Me.grpBD.Controls.Add(Me.btnEditarBD)
		Me.grpBD.Controls.Add(Me.txtClave)
		Me.grpBD.Controls.Add(Me.lblClave)
		Me.grpBD.Controls.Add(Me.txtUsuario)
		Me.grpBD.Controls.Add(Me.lblUsuario)
		Me.grpBD.Controls.Add(Me.txtBase)
		Me.grpBD.Controls.Add(Me.lblBase)
		Me.grpBD.Controls.Add(Me.txtPuerto)
		Me.grpBD.Controls.Add(Me.lblPuertoBD)
		Me.grpBD.Controls.Add(Me.txtServidor)
		Me.grpBD.Controls.Add(Me.lblServidor)
		Me.grpBD.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.grpBD.Location = New System.Drawing.Point(120, 60)
		Me.grpBD.Name = "grpBD"
		Me.grpBD.Size = New System.Drawing.Size(640, 520)
		Me.grpBD.TabIndex = 0
		Me.grpBD.TabStop = False
		Me.grpBD.Text = "Conexión MySQL"
		'
		'cmbPuertos
		'
		Me.cmbPuertos.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
		Me.cmbPuertos.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.cmbPuertos.FormattingEnabled = True
		Me.cmbPuertos.Location = New System.Drawing.Point(277, 126)
		Me.cmbPuertos.Name = "cmbPuertos"
		Me.cmbPuertos.Size = New System.Drawing.Size(179, 37)
		Me.cmbPuertos.TabIndex = 0
		'
		'cmbBaudios
		'
		Me.cmbBaudios.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
		Me.cmbBaudios.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.cmbBaudios.FormattingEnabled = True
		Me.cmbBaudios.Location = New System.Drawing.Point(277, 199)
		Me.cmbBaudios.Name = "cmbBaudios"
		Me.cmbBaudios.Size = New System.Drawing.Size(179, 37)
		Me.cmbBaudios.TabIndex = 1
		'
		'lblPuertos
		'
		Me.lblPuertos.AutoSize = True
		Me.lblPuertos.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.lblPuertos.Location = New System.Drawing.Point(124, 129)
		Me.lblPuertos.Name = "lblPuertos"
		Me.lblPuertos.Size = New System.Drawing.Size(96, 29)
		Me.lblPuertos.TabIndex = 2
		Me.lblPuertos.Text = "Puertos"
		'
		'lblBaudios
		'
		Me.lblBaudios.AutoSize = True
		Me.lblBaudios.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.lblBaudios.Location = New System.Drawing.Point(119, 202)
		Me.lblBaudios.Name = "lblBaudios"
		Me.lblBaudios.Size = New System.Drawing.Size(101, 29)
		Me.lblBaudios.TabIndex = 3
		Me.lblBaudios.Text = "Baudios"
		'
		'btnProbar
		'
		Me.btnProbar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.btnProbar.Location = New System.Drawing.Point(277, 276)
		Me.btnProbar.Name = "btnProbar"
		Me.btnProbar.Size = New System.Drawing.Size(157, 60)
		Me.btnProbar.TabIndex = 4
		Me.btnProbar.Text = "Probar"
		Me.btnProbar.UseVisualStyleBackColor = True
		'
		'lblEstadoPrueba
		'
		Me.lblEstadoPrueba.AutoSize = True
		Me.lblEstadoPrueba.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.lblEstadoPrueba.Location = New System.Drawing.Point(586, 129)
		Me.lblEstadoPrueba.Name = "lblEstadoPrueba"
		Me.lblEstadoPrueba.Size = New System.Drawing.Size(91, 29)
		Me.lblEstadoPrueba.TabIndex = 5
		Me.lblEstadoPrueba.Text = "Prueba"
		'
		'lblPesoPrueba
		'
		Me.lblPesoPrueba.AutoSize = True
		Me.lblPesoPrueba.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.lblPesoPrueba.Location = New System.Drawing.Point(586, 199)
		Me.lblPesoPrueba.Name = "lblPesoPrueba"
		Me.lblPesoPrueba.Size = New System.Drawing.Size(153, 29)
		Me.lblPesoPrueba.TabIndex = 6
		Me.lblPesoPrueba.Text = "Peso Prueba"
		'
		'lblTramaOriginal
		'
		Me.lblTramaOriginal.AutoSize = True
		Me.lblTramaOriginal.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.lblTramaOriginal.Location = New System.Drawing.Point(586, 266)
		Me.lblTramaOriginal.Name = "lblTramaOriginal"
		Me.lblTramaOriginal.Size = New System.Drawing.Size(154, 29)
		Me.lblTramaOriginal.TabIndex = 7
		Me.lblTramaOriginal.Text = "Dato Original"
		'
		'btnGuardar
		'
		Me.btnGuardar.Font = New System.Drawing.Font("Microsoft Sans Serif", 13.8!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
		Me.btnGuardar.Location = New System.Drawing.Point(277, 455)
		Me.btnGuardar.Name = "btnGuardar"
		Me.btnGuardar.Size = New System.Drawing.Size(157, 60)
		Me.btnGuardar.TabIndex = 8
		Me.btnGuardar.Text = "Guardar"
		Me.btnGuardar.UseVisualStyleBackColor = True
		'
		'lblServidor
		'
		Me.lblServidor.AutoSize = True
		Me.lblServidor.Location = New System.Drawing.Point(25, 53)
		Me.lblServidor.Name = "lblServidor"
		Me.lblServidor.Size = New System.Drawing.Size(102, 29)
		Me.lblServidor.TabIndex = 0
		Me.lblServidor.Text = "Servidor"
		'
		'txtServidor
		'
		Me.txtServidor.Location = New System.Drawing.Point(200, 50)
		Me.txtServidor.Name = "txtServidor"
		Me.txtServidor.Size = New System.Drawing.Size(400, 34)
		Me.txtServidor.TabIndex = 1
		'
		'lblPuertoBD
		'
		Me.lblPuertoBD.AutoSize = True
		Me.lblPuertoBD.Location = New System.Drawing.Point(25, 113)
		Me.lblPuertoBD.Name = "lblPuertoBD"
		Me.lblPuertoBD.Size = New System.Drawing.Size(84, 29)
		Me.lblPuertoBD.TabIndex = 2
		Me.lblPuertoBD.Text = "Puerto"
		'
		'txtPuerto
		'
		Me.txtPuerto.Location = New System.Drawing.Point(200, 110)
		Me.txtPuerto.Name = "txtPuerto"
		Me.txtPuerto.Size = New System.Drawing.Size(120, 34)
		Me.txtPuerto.TabIndex = 3
		'
		'lblBase
		'
		Me.lblBase.AutoSize = True
		Me.lblBase.Location = New System.Drawing.Point(25, 173)
		Me.lblBase.Name = "lblBase"
		Me.lblBase.Size = New System.Drawing.Size(67, 29)
		Me.lblBase.TabIndex = 4
		Me.lblBase.Text = "Base"
		'
		'txtBase
		'
		Me.txtBase.Location = New System.Drawing.Point(200, 170)
		Me.txtBase.Name = "txtBase"
		Me.txtBase.Size = New System.Drawing.Size(400, 34)
		Me.txtBase.TabIndex = 5
		'
		'lblUsuario
		'
		Me.lblUsuario.AutoSize = True
		Me.lblUsuario.Location = New System.Drawing.Point(25, 233)
		Me.lblUsuario.Name = "lblUsuario"
		Me.lblUsuario.Size = New System.Drawing.Size(96, 29)
		Me.lblUsuario.TabIndex = 6
		Me.lblUsuario.Text = "Usuario"
		'
		'txtUsuario
		'
		Me.txtUsuario.Location = New System.Drawing.Point(200, 230)
		Me.txtUsuario.Name = "txtUsuario"
		Me.txtUsuario.Size = New System.Drawing.Size(400, 34)
		Me.txtUsuario.TabIndex = 7
		'
		'lblClave
		'
		Me.lblClave.AutoSize = True
		Me.lblClave.Location = New System.Drawing.Point(25, 293)
		Me.lblClave.Name = "lblClave"
		Me.lblClave.Size = New System.Drawing.Size(137, 29)
		Me.lblClave.TabIndex = 8
		Me.lblClave.Text = "Contraseña"
		'
		'txtClave
		'
		Me.txtClave.Location = New System.Drawing.Point(200, 290)
		Me.txtClave.Name = "txtClave"
		Me.txtClave.Size = New System.Drawing.Size(400, 34)
		Me.txtClave.TabIndex = 9
		Me.txtClave.UseSystemPasswordChar = True
		'
		'btnEditarBD
		'
		Me.btnEditarBD.Location = New System.Drawing.Point(25, 360)
		Me.btnEditarBD.Name = "btnEditarBD"
		Me.btnEditarBD.Size = New System.Drawing.Size(170, 60)
		Me.btnEditarBD.TabIndex = 10
		Me.btnEditarBD.Text = "Editar"
		Me.btnEditarBD.UseVisualStyleBackColor = True
		'
		'btnProbarBD
		'
		Me.btnProbarBD.Location = New System.Drawing.Point(215, 360)
		Me.btnProbarBD.Name = "btnProbarBD"
		Me.btnProbarBD.Size = New System.Drawing.Size(170, 60)
		Me.btnProbarBD.TabIndex = 11
		Me.btnProbarBD.Text = "Probar"
		Me.btnProbarBD.UseVisualStyleBackColor = True
		'
		'btnGuardarBD
		'
		Me.btnGuardarBD.Location = New System.Drawing.Point(405, 360)
		Me.btnGuardarBD.Name = "btnGuardarBD"
		Me.btnGuardarBD.Size = New System.Drawing.Size(170, 60)
		Me.btnGuardarBD.TabIndex = 12
		Me.btnGuardarBD.Text = "Guardar"
		Me.btnGuardarBD.UseVisualStyleBackColor = True
		'
		'lblEstadoBD
		'
		Me.lblEstadoBD.Location = New System.Drawing.Point(25, 435)
		Me.lblEstadoBD.Name = "lblEstadoBD"
		Me.lblEstadoBD.Size = New System.Drawing.Size(590, 70)
		Me.lblEstadoBD.TabIndex = 13
		'
		'ucConfiguracion
		'
		Me.AutoScaleDimensions = New System.Drawing.SizeF(8.0!, 16.0!)
		Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
		Me.Controls.Add(Me.tabsConfig)
		Me.Name = "ucConfiguracion"
		Me.Size = New System.Drawing.Size(1600, 900)
		Me.tabsConfig.ResumeLayout(False)
		Me.tabBascula.ResumeLayout(False)
		Me.tabBascula.PerformLayout()
		Me.tabBD.ResumeLayout(False)
		Me.grpBD.ResumeLayout(False)
		Me.grpBD.PerformLayout()
		Me.ResumeLayout(False)

	End Sub

	Friend WithEvents tabsConfig As TabControl
	Friend WithEvents tabBascula As TabPage
	Friend WithEvents tabBD As TabPage
	Friend WithEvents grpBD As GroupBox
	Friend WithEvents cmbPuertos As ComboBox
	Friend WithEvents cmbBaudios As ComboBox
	Friend WithEvents lblPuertos As Label
	Friend WithEvents lblBaudios As Label
	Friend WithEvents btnProbar As Button
	Friend WithEvents BackgroundWorker1 As System.ComponentModel.BackgroundWorker
	Friend WithEvents lblEstadoPrueba As Label
	Friend WithEvents lblPesoPrueba As Label
	Friend WithEvents lblTramaOriginal As Label
	Friend WithEvents btnGuardar As Button
	Friend WithEvents lblServidor As Label
	Friend WithEvents txtServidor As TextBox
	Friend WithEvents lblPuertoBD As Label
	Friend WithEvents txtPuerto As TextBox
	Friend WithEvents lblBase As Label
	Friend WithEvents txtBase As TextBox
	Friend WithEvents lblUsuario As Label
	Friend WithEvents txtUsuario As TextBox
	Friend WithEvents lblClave As Label
	Friend WithEvents txtClave As TextBox
	Friend WithEvents btnEditarBD As Button
	Friend WithEvents btnProbarBD As Button
	Friend WithEvents btnGuardarBD As Button
	Friend WithEvents lblEstadoBD As Label
End Class
