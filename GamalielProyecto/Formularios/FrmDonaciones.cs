using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using RefugioGamaliel.Logica;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Formularios;

/// <summary>
/// Registro de aportes y donaciones de alimento en kg.
/// Solo interfaz gráfica, sin consultas SQL.
/// </summary>
public class FrmDonaciones : Form
{
    // ───────────── Controles públicos (para conectar MySQL) ─────────────
    public TextBox txtDonante = null!;
    public CheckBox chkAnonimo = null!;
    public ComboBox cmbTipoDonante = null!;
    public ComboBox cmbAlimento = null!;
    public TextBox txtCantidadKg = null!;
    public DateTimePicker dtpFechaDonacion = null!;

    public Button btnRegistrarDonacion = null!;
    public Button btnLimpiar = null!;

    public DataGridView dgvDonaciones = null!;
    private int _cargaVersion;

    public FrmDonaciones()
    {
        InicializarComponentes();
        Validacion.ConfigurarSoloLetrasYEspacios(txtDonante, 150, EsDonantePersona);
        Validacion.ConfigurarDecimalPositivo(txtCantidadKg);
        cmbTipoDonante.SelectedIndexChanged += (s, e) =>
        {
            if (EsDonantePersona())
                Validacion.LimpiarNoLetras(txtDonante);
        };
        btnRegistrarDonacion.Click += BtnRegistrarDonacion_Click;
    }

    private bool EsDonantePersona()
        => string.Equals(cmbTipoDonante.SelectedItem?.ToString(), "Persona", StringComparison.Ordinal);

    private void InicializarComponentes()
    {
        SuspendLayout();
        ClientSize = new Size(900, 650);
        MinimumSize = new Size(860, 580);

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Tema.Fondo;
        Font = Tema.Fuente(10f);

        // ───── Título superior ─────
        var lblTitulo = new Label
        {
            Text = "Registro y Control de Donaciones",
            Font = Tema.Fuente(16f, FontStyle.Bold),
            ForeColor = Tema.Primario,
            Location = new Point(25, 20),
            AutoSize = true
        };
        Controls.Add(lblTitulo);

        // ══════════════════════════════════════════════════════════════
        // MITAD SUPERIOR: TARJETA DE REGISTRO (2 FILAS DE CAMPOS)
        // ══════════════════════════════════════════════════════════════
        var pnlFormulario = new Panel
        {
            BackColor = Tema.Tarjeta,
            Location = new Point(25, 65),
            Size = new Size(850, 235),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        var pnlFranja = new Panel
        {
            BackColor = Tema.Exito,
            Dock = DockStyle.Top,
            Height = 5
        };
        pnlFormulario.Controls.Add(pnlFranja);

        var lblSubtitulo = new Label
        {
            Text = "Nueva Entrega de Alimento",
            Font = Tema.Fuente(12f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 18),
            AutoSize = true
        };

        // ───── FILA 1: Donante | CheckBox Anónimo | Tipo de Donante ─────
        var lblDonante = new Label
        {
            Text = "Nombre o Razón Social:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 55),
            AutoSize = true
        };

        txtDonante = new TextBox
        {
            Location = new Point(20, 80),
            Size = new Size(340, 28),
            Font = Tema.Fuente(10f)
        };

        chkAnonimo = new CheckBox
        {
            Text = "Donante Anónimo",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(380, 82),
            AutoSize = true,
            Cursor = Cursors.Hand,
            Font = Tema.Fuente(9.5f, FontStyle.Bold)
        };
        chkAnonimo.CheckedChanged += ChkAnonimo_CheckedChanged;

        var lblTipoDonante = new Label
        {
            Text = "Tipo de Donante:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(555, 55),
            AutoSize = true
        };

        cmbTipoDonante = new ComboBox
        {
            Location = new Point(555, 80),
            Size = new Size(265, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Tema.Fuente(10f)
        };
        cmbTipoDonante.Items.AddRange(new object[] { "Persona", "Empresa", "Institución" });
        cmbTipoDonante.SelectedIndex = 0;

        // ───── FILA 2: Tipo de Alimento | Cantidad (kg) | Fecha | Botones ─────
        var lblAlimento = new Label
        {
            Text = "Tipo de Alimento:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 128),
            AutoSize = true
        };

        cmbAlimento = new ComboBox
        {
            Location = new Point(20, 153),
            Size = new Size(230, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Tema.Fuente(10f)
        };

        var lblCantidad = new Label
        {
            Text = "Cantidad (kg):",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(270, 128),
            AutoSize = true
        };

        txtCantidadKg = new TextBox
        {
            Location = new Point(270, 153),
            Size = new Size(125, 28),
            Font = Tema.Fuente(10f),
            PlaceholderText = "Ej: 25.5"
        };

        var lblFecha = new Label
        {
            Text = "Fecha de Recepción:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(415, 128),
            AutoSize = true
        };

        dtpFechaDonacion = new DateTimePicker
        {
            Location = new Point(415, 153),
            Size = new Size(140, 28),
            Format = DateTimePickerFormat.Short,
            Font = Tema.Fuente(10f)
        };

        btnRegistrarDonacion = new Button
        {
            Text = "Registrar Donación",
            Location = new Point(575, 146),
            Size = new Size(165, 40),
            Font = Tema.Fuente(10f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnRegistrarDonacion, Tema.Exito);

        btnLimpiar = new Button
        {
            Text = "Limpiar",
            Location = new Point(750, 146),
            Size = new Size(70, 40),
            Font = Tema.Fuente(9.5f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnLimpiar, Tema.Neutro, Tema.TextoPrincipal);
        btnLimpiar.Click += BtnLimpiar_Click;

        pnlFormulario.Controls.AddRange(new Control[]
        {
            lblSubtitulo,
            lblDonante, txtDonante,
            chkAnonimo,
            lblTipoDonante, cmbTipoDonante,
            lblAlimento, cmbAlimento,
            lblCantidad, txtCantidadKg,
            lblFecha, dtpFechaDonacion,
            btnRegistrarDonacion, btnLimpiar
        });

        // ══════════════════════════════════════════════════════════════
        // MITAD INFERIOR: HISTORIAL DE DONACIONES (DATAGRIDVIEW)
        // ══════════════════════════════════════════════════════════════
        var lblHistorial = new Label
        {
            Text = "Historial de Donaciones Recibidas",
            Font = Tema.Fuente(12f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(25, 318),
            AutoSize = true
        };
        Controls.Add(lblHistorial);

        var pnlTabla = new Panel
        {
            BackColor = Tema.Tarjeta,
            Padding = new Padding(10),
            Location = new Point(25, 348),
            Size = new Size(850, 260),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        dgvDonaciones = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Tema.Tarjeta,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            RowTemplate = { Height = 34 }
        };

        Tema.HabilitarDobleBuffer(dgvDonaciones);
        dgvDonaciones.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
        dgvDonaciones.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvDonaciones.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Primario;
        dgvDonaciones.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
        dgvDonaciones.ColumnHeadersDefaultCellStyle.Font = Tema.Fuente(10f, FontStyle.Bold);
        dgvDonaciones.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgvDonaciones.ColumnHeadersHeight = 52;
        dgvDonaciones.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        dgvDonaciones.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        dgvDonaciones.ScrollBars = ScrollBars.Both;

        dgvDonaciones.AlternatingRowsDefaultCellStyle.BackColor = Tema.FilaAlterna;
        dgvDonaciones.DefaultCellStyle.SelectionBackColor = Tema.Oscuro ? Color.FromArgb(92, 45, 22) : Color.FromArgb(255, 237, 213);
        dgvDonaciones.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;

        // Columnas solicitadas
        dgvDonaciones.Columns.Add("id_donacion", "ID");
        dgvDonaciones.Columns.Add("donante", "Donante");
        dgvDonaciones.Columns.Add("tipo_donante", "Tipo");
        dgvDonaciones.Columns.Add("alimento", "Alimento");
        dgvDonaciones.Columns.Add("cantidad_kg", "Cantidad (kg)");
        dgvDonaciones.Columns.Add("fecha_donacion", "Fecha");
        dgvDonaciones.Columns.Add("validado_por", "Validado por");

        // Distribución proporcional: conserva legibles los encabezados y datos.
        dgvDonaciones.Columns["id_donacion"].FillWeight = 8;
        dgvDonaciones.Columns["id_donacion"].MinimumWidth = 45;
        dgvDonaciones.Columns["donante"].FillWeight = 18;
        dgvDonaciones.Columns["donante"].MinimumWidth = 85;
        dgvDonaciones.Columns["tipo_donante"].FillWeight = 15;
        dgvDonaciones.Columns["tipo_donante"].MinimumWidth = 85;
        dgvDonaciones.Columns["alimento"].FillWeight = 17;
        dgvDonaciones.Columns["alimento"].MinimumWidth = 85;
        dgvDonaciones.Columns["cantidad_kg"].FillWeight = 15;
        dgvDonaciones.Columns["cantidad_kg"].MinimumWidth = 85;
        dgvDonaciones.Columns["fecha_donacion"].FillWeight = 13;
        dgvDonaciones.Columns["fecha_donacion"].MinimumWidth = 85;
        dgvDonaciones.Columns["validado_por"].FillWeight = 19;
        dgvDonaciones.Columns["validado_por"].MinimumWidth = 85;

        pnlTabla.Controls.Add(dgvDonaciones);

        Controls.Add(pnlFormulario);
        Controls.Add(pnlTabla);

        ResumeLayout(false);
    }

    private void ChkAnonimo_CheckedChanged(object? sender, EventArgs e)
    {
        if (chkAnonimo.Checked)
        {
            txtDonante.Text = "Anónimo";
            txtDonante.Enabled = false;
            cmbTipoDonante.SelectedItem = "Persona";
            cmbTipoDonante.Enabled = false;
        }
        else
        {
            txtDonante.Clear();
            txtDonante.Enabled = true;
            cmbTipoDonante.Enabled = true;
            txtDonante.Focus();
        }
    }

    private void BtnLimpiar_Click(object? sender, EventArgs e)
    {
        if (dgvDonaciones.SelectedRows.Count == 0)
        {
            MessageBox.Show("Seleccione una fila completa de la tabla para eliminarla.", "Sin selección", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var fila = dgvDonaciones.SelectedRows[0];
        int id = Convert.ToInt32(fila.Cells["id_donacion"].Value);
        var confirmacion = MessageBox.Show(
            "¿Está seguro de eliminar la fila seleccionada? Esta acción no se puede deshacer.",
            "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirmacion != DialogResult.Yes) return;

        if (!DonacionService.Eliminar(id, out string error))
        {
            MessageBox.Show(error, "No se pudo eliminar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        LimpiarFormulario();
        CargarDatos();
        MessageBox.Show("La fila seleccionada fue eliminada correctamente.", "Eliminación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void LimpiarFormulario()
    {
        chkAnonimo.Checked = false;
        txtDonante.Clear();
        txtDonante.Enabled = true;
        cmbTipoDonante.SelectedIndex = 0;
        cmbTipoDonante.Enabled = true;
        if (cmbAlimento.Items.Count > 0) cmbAlimento.SelectedIndex = 0;
        txtCantidadKg.Clear();
        dtpFechaDonacion.Value = DateTime.Now;
        txtDonante.Focus();
    }

    /// <summary>Carga alimentos e historial en segundo plano con una sola conexión.</summary>
    public async void CargarDatos()
    {
        int version = ++_cargaVersion;
        int? idActual = (cmbAlimento.SelectedItem as Alimento)?.IdAlimento;

        var resultado = await Task.Run(() =>
        {
            DonacionService.ObtenerDatosPantalla(out var alimentos, out var historial, out string error);
            return (alimentos, historial, error);
        });

        if (IsDisposed || Disposing || version != _cargaVersion)
            return;

        if (resultado.error != "") { MessageBox.Show(resultado.error); return; }

        cmbAlimento.DisplayMember = "Nombre";
        cmbAlimento.ValueMember = "IdAlimento";
        cmbAlimento.DataSource = resultado.alimentos;
        if (idActual is int id && resultado.alimentos.Exists(a => a.IdAlimento == id))
            cmbAlimento.SelectedValue = id;

        dgvDonaciones.SuspendLayout();
        dgvDonaciones.Rows.Clear();
        foreach (var d in resultado.historial)
            dgvDonaciones.Rows.Add(d.IdDonacion, d.Donante, d.TipoDonante, d.Alimento,
                                   d.CantidadKg.ToString("0.00") + " kg",
                                   d.Fecha.ToString("dd/MM/yyyy"), d.ValidadoPor);
        dgvDonaciones.ResumeLayout();
    }

    private void BtnRegistrarDonacion_Click(object? sender, EventArgs e)
    {
        if (cmbAlimento.SelectedValue == null)
        {
            MessageBox.Show("No hay alimentos. Primero agregue uno en Inventario.",
                "Sin alimentos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!Validacion.TryLeerDecimalPositivo(txtCantidadKg.Text, out decimal kg))
        {
            MessageBox.Show("La cantidad debe ser un número mayor que cero. Ejemplo: 25.5",
                "Dato inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtCantidadKg.Focus();
            return;
        }

        string nombre = chkAnonimo.Checked ? "Anónimo" : txtDonante.Text;
        string tipo = cmbTipoDonante.SelectedItem?.ToString() ?? "Persona";
        int idAlimento = Convert.ToInt32(cmbAlimento.SelectedValue);

        if (!DonacionService.Registrar(nombre, tipo, idAlimento, kg, dtpFechaDonacion.Value, out string error))
        {
            MessageBox.Show(error, "No se pudo registrar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        MessageBox.Show("Donación registrada. El inventario fue actualizado.");
        LimpiarFormulario();
        CargarDatos();
    }
}