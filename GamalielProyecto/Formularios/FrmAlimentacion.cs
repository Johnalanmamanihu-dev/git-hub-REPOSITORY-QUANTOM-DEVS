using System;
using System.Drawing;
using System.Windows.Forms;
using RefugioGamaliel.Logica;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Formularios;

/// <summary>
/// Configuración de raciones por tamaño, resumen de consumo diario
/// e historial de descuentos automáticos. Solo interfaz gráfica, sin consultas SQL.
/// </summary>
public class FrmAlimentacion : Form
{
    // ───────────── Controles públicos (para conectar MySQL) ─────────────
    public NumericUpDown nudRacionPequeno = null!;
    public NumericUpDown nudRacionMediano = null!;
    public NumericUpDown nudRacionGrande = null!;
    public Button btnCalcular = null!;

    // Etiquetas del panel resumen (se actualizan desde BD o al recalcular)
    public Label lblDesglosePequenos = null!;
    public Label lblDesgloseMedianos = null!;
    public Label lblDesgloseGrandes = null!;
    public Label lblConsumoTotalDiario = null!;
    public Label lblAutonomiaEstimada = null!;

    public DataGridView dgvConsumoDiario = null!;

    public ComboBox cmbAlimento = null!;
    public Button btnRegistrarConsumo = null!;

    public FrmAlimentacion()
    {
        InicializarComponentes();
        btnRegistrarConsumo.Click += BtnRegistrarConsumo_Click;
        CargarAlimentos();
        cmbAlimento.SelectedIndexChanged += (s, e) => { RecalcularVistaPrevia(); CargarHistorial(); };
        RecalcularVistaPrevia();
        CargarHistorial();
    }

    private void InicializarComponentes()
    {
        SuspendLayout();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Tema.Fondo;
        Font = Tema.Fuente(10f);

        // ───── Título superior ─────
        var lblTitulo = new Label
        {
            Text = "Cálculo de Raciones y Consumo Diario",
            Font = Tema.Fuente(16f, FontStyle.Bold),
            ForeColor = Tema.Primario,
            Location = new Point(25, 20),
            AutoSize = true
        };
        Controls.Add(lblTitulo);

        // ══════════════════════════════════════════════════════════════
        // SUPERIOR IZQUIERDA: PANEL 'PARÁMETROS DE RACIÓN'
        // ══════════════════════════════════════════════════════════════
        var pnlParametros = new Panel
        {
            BackColor = Color.White,
            Location = new Point(25, 65),
            Size = new Size(390, 250),
            Anchor = AnchorStyles.Top | AnchorStyles.Left
        };

        var pnlFranjaIzq = new Panel
        {
            BackColor = Tema.Primario,
            Dock = DockStyle.Top,
            Height = 5
        };
        pnlParametros.Controls.Add(pnlFranjaIzq);

        var lblSubParametros = new Label
        {
            Text = "Parámetros de Ración (g / día)",
            Font = Tema.Fuente(12f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 18),
            AutoSize = true
        };

        // Ración Pequeño
        var lblPeq = new Label
        {
            Text = "Perro Pequeño (g):",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 94),
            AutoSize = true
        };
        nudRacionPequeno = CrearNumericRacion(150, new Point(235, 90));

        // Ración Mediano
        var lblMed = new Label
        {
            Text = "Perro Mediano (g):",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 130),
            AutoSize = true
        };
        nudRacionMediano = CrearNumericRacion(300, new Point(235, 126));

        // Ración Grande
        var lblGra = new Label
        {
            Text = "Perro Grande (g):",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 166),
            AutoSize = true
        };
        nudRacionGrande = CrearNumericRacion(500, new Point(235, 162));

        // Botón Recalcular Consumo (#E67E22)
        btnCalcular = new Button
        {
            Text = "Recalcular",
            BackColor = Tema.Secundario,
            ForeColor = Color.White,
            Location = new Point(20, 200),
            Size = new Size(165, 38),
            FlatStyle = FlatStyle.Flat,
            Font = Tema.Fuente(10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnCalcular.FlatAppearance.BorderSize = 0;
        btnCalcular.Click += (s, e) => RecalcularVistaPrevia();

        btnRegistrarConsumo = new Button
        {
            Text = "Registrar Consumo",
            BackColor = Color.FromArgb(39, 174, 96),
            ForeColor = Color.White,
            Location = new Point(200, 200),
            Size = new Size(165, 38),
            FlatStyle = FlatStyle.Flat,
            Font = Tema.Fuente(10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnRegistrarConsumo.FlatAppearance.BorderSize = 0;

        var lblAlimento = new Label
        {
            Text = "Alimento a descontar:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 54),
            AutoSize = true
        };
        cmbAlimento = new ComboBox
        {
            Location = new Point(200, 50),
            Size = new Size(165, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Tema.Fuente(10f)
        };

        pnlParametros.Controls.AddRange(new Control[]
        {
            lblSubParametros,
            lblAlimento, cmbAlimento,
            lblPeq, nudRacionPequeno,
            lblMed, nudRacionMediano,
            lblGra, nudRacionGrande,
            btnCalcular, btnRegistrarConsumo
        });

        // ══════════════════════════════════════════════════════════════
        // SUPERIOR DERECHA: PANEL RESUMEN DE CONSUMO POR TAMAÑO
        // ══════════════════════════════════════════════════════════════
        var pnlResumen = new Panel
        {
            BackColor = Color.White,
            Location = new Point(435, 65),
            Size = new Size(440, 250),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        var pnlFranjaDer = new Panel
        {
            BackColor = Tema.Secundario,
            Dock = DockStyle.Top,
            Height = 5
        };
        pnlResumen.Controls.Add(pnlFranjaDer);

        var lblSubResumen = new Label
        {
            Text = "Desglose de Consumo Diario Estimado",
            Font = Tema.Fuente(12f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 18),
            AutoSize = true
        };

        lblDesglosePequenos = new Label
        {
            Text = "• Pequeños (20 × 0.15 kg): 3.00 kg/día",
            ForeColor = Tema.TextoPrincipal,
            Font = Tema.Fuente(10f),
            Location = new Point(20, 58),
            AutoSize = true
        };

        lblDesgloseMedianos = new Label
        {
            Text = "• Medianos (15 × 0.30 kg): 4.50 kg/día",
            ForeColor = Tema.TextoPrincipal,
            Font = Tema.Fuente(10f),
            Location = new Point(20, 88),
            AutoSize = true
        };

        lblDesgloseGrandes = new Label
        {
            Text = "• Grandes (10 × 0.50 kg): 5.00 kg/día",
            ForeColor = Tema.TextoPrincipal,
            Font = Tema.Fuente(10f),
            Location = new Point(20, 118),
            AutoSize = true
        };

        var pnlSeparador = new Panel
        {
            BackColor = Color.FromArgb(224, 230, 237),
            Location = new Point(20, 152),
            Size = new Size(395, 1),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        lblConsumoTotalDiario = new Label
        {
            Text = "Consumo Total Diario: 12.50 kg/día",
            Font = Tema.Fuente(12.5f, FontStyle.Bold),
            ForeColor = Tema.Primario,
            Location = new Point(20, 165),
            AutoSize = true
        };

        lblAutonomiaEstimada = new Label
        {
            Text = "Autonomía con stock actual (120 kg): 9.6 días",
            Font = Tema.Fuente(9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(39, 174, 96), // Verde esmeralda
            Location = new Point(20, 198),
            AutoSize = true
        };

        pnlResumen.Controls.AddRange(new Control[]
        {
            lblSubResumen,
            lblDesglosePequenos,
            lblDesgloseMedianos,
            lblDesgloseGrandes,
            pnlSeparador,
            lblConsumoTotalDiario,
            lblAutonomiaEstimada
        });

        // ══════════════════════════════════════════════════════════════
        // PARTE INFERIOR: HISTORIAL DE DESCUENTOS DIARIOS
        // ══════════════════════════════════════════════════════════════
        var lblTablaTitulo = new Label
        {
            Text = "Registro de Descuentos Diarios Automáticos",
            Font = Tema.Fuente(12f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(25, 322),
            AutoSize = true
        };
        Controls.Add(lblTablaTitulo);

        var pnlTabla = new Panel
        {
            BackColor = Color.White,
            Location = new Point(25, 352),
            Size = new Size(850, 255),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        dgvConsumoDiario = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            RowTemplate = { Height = 34 }
        };

        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.Font = Tema.Fuente(10f, FontStyle.Bold);
        dgvConsumoDiario.ColumnHeadersHeight = 40;

        dgvConsumoDiario.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        dgvConsumoDiario.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 234, 248);
        dgvConsumoDiario.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;

        // Columnas solicitadas
        dgvConsumoDiario.Columns.Add("fecha", "Fecha");
        dgvConsumoDiario.Columns.Add("pequenos", "Perros Pequeños");
        dgvConsumoDiario.Columns.Add("medianos", "Medianos");
        dgvConsumoDiario.Columns.Add("grandes", "Grandes");
        dgvConsumoDiario.Columns.Add("total_consumido", "Total Consumido (kg)");
        dgvConsumoDiario.Columns.Add("autonomia", "Autonomía (días)");

        pnlTabla.Controls.Add(dgvConsumoDiario);

        Controls.Add(pnlParametros);
        Controls.Add(pnlResumen);
        Controls.Add(pnlTabla);

        ResumeLayout(false);
    }

    private NumericUpDown CrearNumericRacion(decimal valorInicial, Point ubicacion)
    {
        return new NumericUpDown
        {
            Location = ubicacion,
            Size = new Size(130, 28),
            Minimum = 50,
            Maximum = 2000,
            Increment = 25,
            Value = valorInicial,
            Font = Tema.Fuente(10f),
            TextAlign = HorizontalAlignment.Right
        };
    }

    private int? IdAlimentoSeleccionado =>
        cmbAlimento.SelectedValue == null ? null : Convert.ToInt32(cmbAlimento.SelectedValue);

    private void CargarAlimentos()
    {
        var lista = InventarioService.Listar(out string error);
        if (error != "") { MessageBox.Show(error); return; }

        cmbAlimento.DisplayMember = "Nombre";
        cmbAlimento.ValueMember = "IdAlimento";
        cmbAlimento.DataSource = lista;
    }

    /// <summary>
    /// Calcula con los perros REALES de la BD y el stock REAL del alimento elegido:
    /// CT = (P * rP) + (M * rM) + (G * rG)
    /// </summary>
    public void RecalcularVistaPrevia()
    {
        var (cantPeq, cantMed, cantGra) = AlimentacionService.ContarPerrosPorTamano(out string error);
        if (error != "") { MessageBox.Show(error); return; }

        decimal kgPeq = nudRacionPequeno.Value / 1000m;
        decimal kgMed = nudRacionMediano.Value / 1000m;
        decimal kgGra = nudRacionGrande.Value / 1000m;

        decimal subPeq = cantPeq * kgPeq;
        decimal subMed = cantMed * kgMed;
        decimal subGra = cantGra * kgGra;
        decimal totalDiario = subPeq + subMed + subGra;

        lblDesglosePequenos.Text = $"• Pequeños ({cantPeq} × {kgPeq:0.00} kg): {subPeq:0.00} kg/día";
        lblDesgloseMedianos.Text = $"• Medianos ({cantMed} × {kgMed:0.00} kg): {subMed:0.00} kg/día";
        lblDesgloseGrandes.Text = $"• Grandes ({cantGra} × {kgGra:0.00} kg): {subGra:0.00} kg/día";
        lblConsumoTotalDiario.Text = $"Consumo Total Diario: {totalDiario:0.00} kg/día";

        if (IdAlimentoSeleccionado is not int idAlimento)
        {
            lblAutonomiaEstimada.Text = "Agregue un alimento en Inventario.";
            lblAutonomiaEstimada.ForeColor = Tema.Alerta;
            return;
        }
        if (totalDiario <= 0)
        {
            lblAutonomiaEstimada.Text = "No hay perros registrados.";
            lblAutonomiaEstimada.ForeColor = Tema.Alerta;
            return;
        }

        decimal stock = AlimentacionService.ObtenerStock(idAlimento, out string errStock);
        if (errStock != "") { MessageBox.Show(errStock); return; }

        decimal dias = stock / totalDiario;
        lblAutonomiaEstimada.Text = $"Autonomía con stock actual ({stock:0.0} kg): {dias:0.0} días";
        lblAutonomiaEstimada.ForeColor = dias < 7m ? Tema.Alerta : Color.FromArgb(39, 174, 96);
    }

    private void CargarHistorial()
    {
        dgvConsumoDiario.Rows.Clear();
        if (IdAlimentoSeleccionado is not int idAlimento) return;

        var lista = AlimentacionService.ListarHistorial(idAlimento, out string error);
        if (error != "") { MessageBox.Show(error); return; }

        foreach (var c in lista)
            dgvConsumoDiario.Rows.Add(c.Fecha.ToString("dd/MM/yyyy"), c.Pequenos, c.Medianos, c.Grandes,
                                      c.TotalKg.ToString("0.00") + " kg",
                                      c.DiasAutonomia?.ToString("0.0") ?? "—");
    }

    private void BtnRegistrarConsumo_Click(object? sender, EventArgs e)
    {
        if (IdAlimentoSeleccionado is not int idAlimento)
        {
            MessageBox.Show("No hay alimentos. Agregue uno en Inventario.");
            return;
        }

        var confirmar = MessageBox.Show(
            "Se registrará el consumo de hoy y se descontará del inventario. ¿Continuar?",
            "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirmar != DialogResult.Yes) return;

        var r = AlimentacionService.RegistrarConsumoDelDia(idAlimento,
            nudRacionPequeno.Value, nudRacionMediano.Value, nudRacionGrande.Value, out string error);
        if (r == null) { MessageBox.Show(error); return; }

        MessageBox.Show($"Consumo registrado: {r.TotalKg:0.00} kg.{Environment.NewLine}" +
                        $"Stock restante: {r.StockRestanteKg:0.00} kg ({r.DiasAutonomia:0.0} días).");
        RecalcularVistaPrevia();
        CargarHistorial();
    }
}