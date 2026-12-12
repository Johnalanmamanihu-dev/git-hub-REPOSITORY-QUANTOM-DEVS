using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using RefugioGamaliel.Logica;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Formularios;

/// <summary>
/// Control de inventario de alimentos en bodega (kg).
/// Solo interfaz gráfica, sin consultas SQL.
/// </summary>
public class FrmInventario : Form
{
    // ───────────── Controles públicos (para conectar MySQL) ─────────────
    public TextBox txtNombreAlimento = null!;
    public TextBox txtDescripcion = null!;
    public TextBox txtStockInicial = null!;

    public Button btnAgregarAlimento = null!;
    public Button btnActualizarStock = null!;
    public Button btnLimpiar = null!;

    public DataGridView dgvInventario = null!;

    private int? _idSeleccionado = null;
    private int _cargaVersion;

    public FrmInventario()
    {
        InicializarComponentes();
        txtNombreAlimento.MaxLength = 100;
        txtDescripcion.MaxLength = 255;
        Validacion.ConfigurarDecimalPositivo(txtStockInicial);
        btnAgregarAlimento.Click += BtnAgregarAlimento_Click;
        btnActualizarStock.Click += BtnActualizarStock_Click;
        AplicarPermisosPorRol();
        Load += (s, e) => AplicarPermisosPorRol();
    }

    public void AplicarPermisosPorRol()
    {
        bool esAdmin = Sesion.EsAdministrador;
        btnLimpiar.Visible = esAdmin;
        btnLimpiar.Enabled = esAdmin;
        btnActualizarStock.Width = esAdmin ? 140 : 205;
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
            Text = "Control de Inventario de Alimentos",
            Font = Tema.Fuente(16f, FontStyle.Bold),
            ForeColor = Tema.Primario,
            Location = new Point(25, 20),
            AutoSize = true
        };
        Controls.Add(lblTitulo);

        // ══════════════════════════════════════════════════════════════
        // PARTE SUPERIOR: TARJETA HORIZONTAL DE GESTIÓN
        // ══════════════════════════════════════════════════════════════
        var pnlSuperior = new Panel
        {
            BackColor = Tema.Tarjeta,
            Location = new Point(25, 65),
            Size = new Size(850, 165),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        var pnlFranja = new Panel
        {
            BackColor = Tema.Primario,
            Dock = DockStyle.Top,
            Height = 5
        };
        pnlSuperior.Controls.Add(pnlFranja);

        var lblSubtitulo = new Label
        {
            Text = "Registro y Ajuste de Existencias en Bodega",
            Font = Tema.Fuente(11.5f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 16),
            AutoSize = true
        };

        // Campo 1: Marca o Tipo de Alimento
        var lblNombre = new Label
        {
            Text = "Marca o Tipo de Alimento:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(20, 48),
            AutoSize = true
        };

        txtNombreAlimento = new TextBox
        {
            Location = new Point(20, 72),
            Size = new Size(210, 28),
            Font = Tema.Fuente(10f),
            PlaceholderText = "Ej: Croquetas Adulto"
        };

        // Campo 2: Descripción / Etapa
        var lblDescripcion = new Label
        {
            Text = "Descripción / Etapa:",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(245, 48),
            AutoSize = true
        };

        txtDescripcion = new TextBox
        {
            Location = new Point(245, 72),
            Size = new Size(240, 28),
            Font = Tema.Fuente(10f),
            PlaceholderText = "Ej: Saco 25 kg - Perro adulto"
        };

        // Campo 3: Stock (kg)
        var lblStock = new Label
        {
            Text = "Stock (kg):",
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(500, 48),
            AutoSize = true
        };

        txtStockInicial = new TextBox
        {
            Location = new Point(500, 72),
            Size = new Size(105, 28),
            Font = Tema.Fuente(10f),
            PlaceholderText = "0.00"
        };

        // Botones de acción
        btnAgregarAlimento = new Button
        {
            Text = "Agregar Alimento",
            Location = new Point(620, 45),
            Size = new Size(205, 36),
            Font = Tema.Fuente(9.5f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnAgregarAlimento, Tema.Secundario);

        btnActualizarStock = new Button
        {
            Text = "Actualizar Stock",
            Location = new Point(620, 88),
            Size = new Size(140, 36),
            Font = Tema.Fuente(9.5f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnActualizarStock, Tema.AzulAcero);

        btnLimpiar = new Button
        {
            Text = "Limpiar",
            Location = new Point(765, 88),
            Size = new Size(60, 36),
            Font = Tema.Fuente(9f, FontStyle.Bold)
        };
        Tema.EstilizarBoton(btnLimpiar, Tema.Neutro, Tema.TextoPrincipal);
        btnLimpiar.Click += BtnLimpiar_Click;

        // Nota visual de unidad estándar
        var lblNotaUnidad = new Label
        {
            Text = "* Todas las existencias se contabilizan en kilogramos (kg) para el cálculo automático de autonomía.",
            ForeColor = Color.FromArgb(145, 130, 120),
            Font = Tema.Fuente(8.5f, FontStyle.Italic),
            Location = new Point(20, 118),
            AutoSize = true
        };

        pnlSuperior.Controls.AddRange(new Control[]
        {
            lblSubtitulo,
            lblNombre, txtNombreAlimento,
            lblDescripcion, txtDescripcion,
            lblStock, txtStockInicial,
            btnAgregarAlimento, btnActualizarStock, btnLimpiar,
            lblNotaUnidad
        });

        // ══════════════════════════════════════════════════════════════
        // PARTE INFERIOR: TABLA DE INVENTARIO DE ANCHO COMPLETO
        // ══════════════════════════════════════════════════════════════
        var lblTablaTitulo = new Label
        {
            Text = "Existencias Actuales en Bodega",
            Font = Tema.Fuente(12f, FontStyle.Bold),
            ForeColor = Tema.TextoPrincipal,
            Location = new Point(25, 250),
            AutoSize = true
        };
        Controls.Add(lblTablaTitulo);

        var pnlTabla = new Panel
        {
            BackColor = Tema.Tarjeta,
            Padding = new Padding(10),
            Location = new Point(25, 280),
            Size = new Size(850, 325),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        dgvInventario = new DataGridView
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
            RowTemplate = { Height = 36 }
        };

        // Cabecera terracota/naranja (evita azul en columna ID seleccionada)
        Tema.HabilitarDobleBuffer(dgvInventario);
        dgvInventario.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
        dgvInventario.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvInventario.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Primario;
        dgvInventario.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
        dgvInventario.ColumnHeadersDefaultCellStyle.Font = Tema.Fuente(10f, FontStyle.Bold);
        dgvInventario.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgvInventario.ColumnHeadersHeight = 52;
        dgvInventario.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        dgvInventario.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        dgvInventario.ScrollBars = ScrollBars.Both;

        // Filas alternas y selección cálida
        dgvInventario.AlternatingRowsDefaultCellStyle.BackColor = Tema.FilaAlterna;
        dgvInventario.DefaultCellStyle.SelectionBackColor = Tema.Oscuro ? Color.FromArgb(92, 45, 22) : Color.FromArgb(255, 237, 213);
        dgvInventario.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;

        // Columnas solicitadas
        dgvInventario.Columns.Add("id_alimento", "ID");
        dgvInventario.Columns.Add("nombre", "Alimento");
        dgvInventario.Columns.Add("descripcion", "Descripción");
        dgvInventario.Columns.Add("stock_kg", "Stock Disponible (kg)");
        dgvInventario.Columns.Add("unidad_medida", "Unidad");

        // Distribución proporcional: conserva legibles los encabezados y datos.
        dgvInventario.Columns["id_alimento"].FillWeight = 8;
        dgvInventario.Columns["id_alimento"].MinimumWidth = 45;
        dgvInventario.Columns["nombre"].FillWeight = 22;
        dgvInventario.Columns["nombre"].MinimumWidth = 85;
        dgvInventario.Columns["descripcion"].FillWeight = 32;
        dgvInventario.Columns["descripcion"].MinimumWidth = 85;
        dgvInventario.Columns["stock_kg"].FillWeight = 22;
        dgvInventario.Columns["stock_kg"].MinimumWidth = 85;
        dgvInventario.Columns["unidad_medida"].FillWeight = 16;
        dgvInventario.Columns["unidad_medida"].MinimumWidth = 85;

        // Al hacer clic en una fila, carga los datos arriba para facilitar "Actualizar Stock"
        dgvInventario.CellClick += DgvInventario_CellClick;

        pnlTabla.Controls.Add(dgvInventario);

        Controls.Add(pnlSuperior);
        Controls.Add(pnlTabla);

        ResumeLayout(false);
    }

    private void DgvInventario_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0) return;

        var fila = dgvInventario.Rows[e.RowIndex];
        _idSeleccionado = Convert.ToInt32(fila.Cells["id_alimento"].Value);
        txtNombreAlimento.Text = fila.Cells["nombre"].Value?.ToString() ?? string.Empty;
        txtDescripcion.Text = fila.Cells["descripcion"].Value?.ToString() ?? string.Empty;
        txtStockInicial.Text = fila.Cells["stock_kg"].Value?.ToString() ?? string.Empty;
    }

    private void BtnLimpiar_Click(object? sender, EventArgs e)
    {
        if (!Sesion.EsAdministrador)
        {
            MessageBox.Show(this, "No tiene permisos para eliminar alimentos del inventario.", "Acceso denegado",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (dgvInventario.SelectedRows.Count == 0)
        {
            MessageBox.Show("Seleccione una fila completa de la tabla para eliminarla.", "Sin selección", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var fila = dgvInventario.SelectedRows[0];
        int id = Convert.ToInt32(fila.Cells["id_alimento"].Value);
        var confirmacion = MessageBox.Show(
            "¿Está seguro de eliminar la fila seleccionada? Esta acción no se puede deshacer.",
            "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirmacion != DialogResult.Yes) return;

        if (!InventarioService.Eliminar(id, out string error))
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
        _idSeleccionado = null;
        txtNombreAlimento.Clear();
        txtDescripcion.Clear();
        txtStockInicial.Clear();
        txtNombreAlimento.Focus();
    }

    public async void CargarDatos()
    {
        int version = ++_cargaVersion;

        var resultado = await Task.Run(() =>
        {
            var lista = InventarioService.Listar(out string error);
            return (lista, error);
        });

        if (IsDisposed || Disposing || version != _cargaVersion)
            return;

        if (resultado.error != "") { MessageBox.Show(resultado.error); return; }

        dgvInventario.SuspendLayout();
        dgvInventario.Rows.Clear();
        foreach (var a in resultado.lista)
            dgvInventario.Rows.Add(a.IdAlimento, a.Nombre, a.Descripcion, a.StockKg.ToString("0.00"), a.UnidadMedida);
        dgvInventario.ResumeLayout();
    }

    private void BtnAgregarAlimento_Click(object? sender, EventArgs e)
    {
        decimal stock = 0;
        if (!string.IsNullOrWhiteSpace(txtStockInicial.Text) &&
            !Validacion.TryLeerDecimalPositivo(txtStockInicial.Text, out stock, permitirCero: true))
        {
            MessageBox.Show("El stock debe ser un número mayor o igual a cero. Ejemplo: 25.5",
                "Dato inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtStockInicial.Focus();
            return;
        }

        if (!InventarioService.Agregar(txtNombreAlimento.Text, txtDescripcion.Text, stock, out string error))
        {
            MessageBox.Show(error, "No se pudo guardar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        LimpiarFormulario();
        CargarDatos();
    }

    private void BtnActualizarStock_Click(object? sender, EventArgs e)
    {
        if (_idSeleccionado == null)
        {
            MessageBox.Show("Seleccione un alimento de la tabla primero.",
                "Sin selección", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!Validacion.TryLeerDecimalPositivo(txtStockInicial.Text, out decimal stock, permitirCero: true))
        {
            MessageBox.Show("El stock debe ser un número mayor o igual a cero. Ejemplo: 25.5",
                "Dato inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtStockInicial.Focus();
            return;
        }

        if (!InventarioService.Modificar(_idSeleccionado.Value, txtNombreAlimento.Text, txtDescripcion.Text, stock, out string error))
        {
            MessageBox.Show(error, "No se pudo modificar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        LimpiarFormulario();
        CargarDatos();
    }
}