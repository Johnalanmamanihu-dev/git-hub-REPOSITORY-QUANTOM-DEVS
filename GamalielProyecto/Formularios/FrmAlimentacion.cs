using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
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

    private (int Pequenos, int Medianos, int Grandes) _conteoPerros;
    private bool _datosCargados;
    private bool _cargandoCombos;
    private int _cargaVersion;
    private int _historialVersion;

    public FrmAlimentacion()
    {
        InicializarComponentes();
        btnRegistrarConsumo.Click += BtnRegistrarConsumo_Click;
        cmbAlimento.SelectedIndexChanged += (s, e) =>
        {
            if (_cargandoCombos) return;
            RecalcularVistaPrevia();
            _ = CargarHistorialAsync();
        };
    }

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
            BackColor = Tema.Tarjeta,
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

        // Botón Recalcular Consumo
        btnCalcular = new Button
        {
            Text = "Recalcular",
            Location = new Point(20, 200),
            Size = new Size(165, 38),
            Font = Tema.Fuente(10f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnCalcular, Tema.Secundario);
        btnCalcular.Click += (s, e) => RecalcularVistaPrevia();

        btnRegistrarConsumo = new Button
        {
            Text = "Registrar Consumo",
            Location = new Point(200, 200),
            Size = new Size(165, 38),
            Font = Tema.Fuente(10f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnRegistrarConsumo, Tema.Exito);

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
            BackColor = Tema.Tarjeta,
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
            Text = "• Pequeños: ...",
            ForeColor = Tema.TextoPrincipal,
            Font = Tema.Fuente(10f),
            Location = new Point(20, 58),
            AutoSize = true
        };

        lblDesgloseMedianos = new Label
        {
            Text = "• Medianos: ...",
            ForeColor = Tema.TextoPrincipal,
            Font = Tema.Fuente(10f),
            Location = new Point(20, 88),
            AutoSize = true
        };

        lblDesgloseGrandes = new Label
        {
            Text = "• Grandes: ...",
            ForeColor = Tema.TextoPrincipal,
            Font = Tema.Fuente(10f),
            Location = new Point(20, 118),
            AutoSize = true
        };

        var pnlSeparador = new Panel
        {
            BackColor = Tema.Borde,
            Location = new Point(20, 152),
            Size = new Size(395, 1),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        lblConsumoTotalDiario = new Label
        {
            Text = "Consumo Total Diario: ...",
            Font = Tema.Fuente(12.5f, FontStyle.Bold),
            ForeColor = Tema.Primario,
            Location = new Point(20, 165),
            AutoSize = true
        };

        lblAutonomiaEstimada = new Label
        {
            Text = "Cargando datos...",
            Font = Tema.Fuente(9.5f, FontStyle.Bold),
            ForeColor = Tema.Exito,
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
            BackColor = Tema.Tarjeta,
            Padding = new Padding(10),
            Location = new Point(25, 352),
            Size = new Size(850, 255),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        dgvConsumoDiario = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Tema.Tarjeta,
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

        Tema.HabilitarDobleBuffer(dgvConsumoDiario);
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Primario;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.Font = Tema.Fuente(10f, FontStyle.Bold);
        dgvConsumoDiario.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgvConsumoDiario.ColumnHeadersHeight = 52;
        dgvConsumoDiario.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        dgvConsumoDiario.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        dgvConsumoDiario.ScrollBars = ScrollBars.Both;

        dgvConsumoDiario.AlternatingRowsDefaultCellStyle.BackColor = Tema.FilaAlterna;
        dgvConsumoDiario.DefaultCellStyle.SelectionBackColor = Tema.Oscuro ? Color.FromArgb(92, 45, 22) : Color.FromArgb(255, 237, 213);
        dgvConsumoDiario.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;

        // Columnas solicitadas
        dgvConsumoDiario.Columns.Add("fecha", "Fecha");
        dgvConsumoDiario.Columns.Add("pequenos", "Perros Pequeños");
        dgvConsumoDiario.Columns.Add("medianos", "Medianos");
        dgvConsumoDiario.Columns.Add("grandes", "Grandes");
        dgvConsumoDiario.Columns.Add("total_consumido", "Total Consumido (kg)");
        dgvConsumoDiario.Columns.Add("autonomia", "Autonomía (días)");

        // Distribución proporcional: conserva legibles los encabezados y datos.
        dgvConsumoDiario.Columns["fecha"].FillWeight = 14;
        dgvConsumoDiario.Columns["fecha"].MinimumWidth = 85;
        dgvConsumoDiario.Columns["pequenos"].FillWeight = 18;
        dgvConsumoDiario.Columns["pequenos"].MinimumWidth = 85;
        dgvConsumoDiario.Columns["medianos"].FillWeight = 14;
        dgvConsumoDiario.Columns["medianos"].MinimumWidth = 85;
        dgvConsumoDiario.Columns["grandes"].FillWeight = 14;
        dgvConsumoDiario.Columns["grandes"].MinimumWidth = 85;
        dgvConsumoDiario.Columns["total_consumido"].FillWeight = 21;
        dgvConsumoDiario.Columns["total_consumido"].MinimumWidth = 85;
        dgvConsumoDiario.Columns["autonomia"].FillWeight = 19;
        dgvConsumoDiario.Columns["autonomia"].MinimumWidth = 85;

        pnlTabla.Controls.Add(dgvConsumoDiario);

        Controls.Add(pnlParametros);
        Controls.Add(pnlResumen);
        Controls.Add(pnlTabla);

        ResumeLayout(false);
    }

    private NumericUpDown CrearNumericRacion(decimal valorInicial, Point ubicacion)
    {
        var nud = new NumericUpDown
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
        Validacion.ConfigurarSoloEnteros(nud);
        return nud;
    }

    private Alimento? AlimentoSeleccionado => cmbAlimento.SelectedItem as Alimento;
    private int? IdAlimentoSeleccionado => AlimentoSeleccionado?.IdAlimento;

    /// <summary>Carga alimentos, conteo de perros e historial en segundo plano usando una sola conexión.</summary>
    public async void CargarDatos()
    {
        int version = ++_cargaVersion;
        int? idActual = IdAlimentoSeleccionado;

        var resultado = await Task.Run(() =>
        {
            AlimentacionService.ObtenerDatosPantalla(idActual, out var alimentos, out var conteo,
                out var historial, out var idSel, out string error);
            return (alimentos, conteo, historial, idSel, error);
        });

        if (IsDisposed || Disposing || version != _cargaVersion)
            return;

        if (resultado.error != "") { MessageBox.Show(resultado.error); return; }

        _conteoPerros = resultado.conteo;
        _datosCargados = true;

        _cargandoCombos = true;
        try
        {
            cmbAlimento.DisplayMember = "Nombre";
            cmbAlimento.ValueMember = "IdAlimento";
            cmbAlimento.DataSource = resultado.alimentos;
            if (resultado.idSel is int idSel)
                cmbAlimento.SelectedValue = idSel;
        }
        finally
        {
            _cargandoCombos = false;
        }

        RecalcularVistaPrevia();
        MostrarHistorial(resultado.historial);
    }

    /// <summary>
    /// Recalcula la vista previa usando los conteos y stock ya cargados en memoria (sin bloquear la UI).
    /// CT = (P * rP) + (M * rM) + (G * rG)
    /// </summary>
    public void RecalcularVistaPrevia()
    {
        ValidateChildren();
        if (!_datosCargados)
        {
            CargarDatos();
            return;
        }

        var (cantPeq, cantMed, cantGra) = _conteoPerros;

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

        if (AlimentoSeleccionado is not Alimento alimento)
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

        decimal stock = alimento.StockKg;
        decimal dias = stock / totalDiario;
        lblAutonomiaEstimada.Text = $"Autonomía con stock actual ({stock:0.0} kg): {dias:0.0} días";
        lblAutonomiaEstimada.ForeColor = dias < 7m ? Tema.Alerta : Tema.Exito;
    }

    private async Task CargarHistorialAsync()
    {
        if (IdAlimentoSeleccionado is not int idAlimento)
        {
            dgvConsumoDiario.Rows.Clear();
            return;
        }

        int version = ++_historialVersion;
        var resultado = await Task.Run(() =>
        {
            var lista = AlimentacionService.ListarHistorial(idAlimento, out string error);
            return (lista, error);
        });

        if (IsDisposed || Disposing || version != _historialVersion)
            return;

        if (resultado.error != "") { MessageBox.Show(resultado.error); return; }
        MostrarHistorial(resultado.lista);
    }

    private void MostrarHistorial(List<ConsumoDia> lista)
    {
        dgvConsumoDiario.SuspendLayout();
        dgvConsumoDiario.Rows.Clear();
        foreach (var c in lista)
            dgvConsumoDiario.Rows.Add(c.Fecha.ToString("dd/MM/yyyy"), c.Pequenos, c.Medianos, c.Grandes,
                                      c.TotalKg.ToString("0.00") + " kg",
                                      c.DiasAutonomia?.ToString("0.0") ?? "—");
        dgvConsumoDiario.ResumeLayout();
    }

    private void BtnRegistrarConsumo_Click(object? sender, EventArgs e)
    {
        ValidateChildren();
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
        CargarDatos();
    }
}