using System;
using System.Drawing;
using System.Windows.Forms;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Formularios;

public class FrmContacto : Form
{
    public FrmContacto(string titulo, string mensaje, string telefono)
    {
        SuspendLayout();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Tema.AplicarFormulario(this, titulo, 440, 320);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;

        var pnlEncabezado = new Panel
        {
            Dock = DockStyle.Top,
            Height = 80,
            BackColor = Tema.Primario
        };

        var lblTitulo = new Label
        {
            Text = titulo,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Tema.Fuente(16f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };
        pnlEncabezado.Controls.Add(lblTitulo);

        var tarjeta = Tema.CrearTarjeta(380, 150);
        tarjeta.Location = new Point(30, 100);

        var lblMensaje = new Label
        {
            Text = mensaje,
            AutoSize = false,
            Location = new Point(20, 16),
            Size = new Size(340, 70),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Tema.Fuente(10.5f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            BackColor = Color.Transparent
        };

        var lblTelefono = new Label
        {
            Text = telefono,
            AutoSize = false,
            Location = new Point(20, 92),
            Size = new Size(340, 40),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Tema.Fuente(18f, FontStyle.Bold),
            ForeColor = Tema.Secundario,
            BackColor = Color.Transparent
        };
        tarjeta.Controls.Add(lblMensaje);
        tarjeta.Controls.Add(lblTelefono);

        var btnCerrar = Tema.BotonPrincipal("Cerrar", 140, 38);
        btnCerrar.Location = new Point((440 - 140) / 2, 266);
        btnCerrar.DialogResult = DialogResult.OK;

        Controls.Add(btnCerrar);
        Controls.Add(tarjeta);
        Controls.Add(pnlEncabezado);

        AcceptButton = btnCerrar;
        CancelButton = btnCerrar;

        ResumeLayout(false);
    }
}
