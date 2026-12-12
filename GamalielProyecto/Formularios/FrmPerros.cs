using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using RefugioGamaliel.Logica;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Formularios
{
    public class FrmPerros : Form
    {
        // Controles públicos
        public TextBox txtNombrePerro = null!;
        public ComboBox cmbTamano = null!;
        public DateTimePicker dtpFechaIngreso = null!;
        public Label lblRacionEstimada = null!;

        public Button btnGuardar = null!;
        public Button btnEditar = null!;
        public Button btnEliminar = null!;
        public Button btnLimpiar = null!;

        public DataGridView dgvPerros = null!;
        private int _cargaVersion;

        public FrmPerros()
        {
            ConfigurarFormulario();
            InicializarComponentes();
            ConectarEventos();
            AplicarPermisosPorRol();
            Load += (s, e) => AplicarPermisosPorRol();
        }

        public void AplicarPermisosPorRol()
        {
            bool esAdmin = Sesion.EsAdministrador;
            btnEliminar.Visible = esAdmin;
            btnEliminar.Enabled = esAdmin;
            btnLimpiar.Location = esAdmin ? new Point(20, 456) : new Point(20, 408);
        }

        private void ConfigurarFormulario()
        {
            this.Text = "Registro de Perros - Refugio Gamaliel";
            this.BackColor = Tema.Fondo;
            this.FormBorderStyle = FormBorderStyle.None; // Listo para incrustar en FrmPrincipal
            this.Size = new Size(920, 650);
            this.Font = Tema.Fuente(10F);
        }

        private void InicializarComponentes()
        {
            // Título superior de la vista
            Label lblTituloVista = new Label
            {
                Text = "Gestión de Población Canina",
                Font = Tema.Fuente(16F, FontStyle.Bold),
                ForeColor = Tema.Primario,
                Location = new Point(25, 20),
                AutoSize = true
            };
            this.Controls.Add(lblTituloVista);

            // ==========================================
            // PANEL IZQUIERDO: FORMULARIO DE REGISTRO
            // ==========================================
            Panel pnlFormulario = new Panel
            {
                BackColor = Tema.Tarjeta,
                Location = new Point(25, 65),
                Size = new Size(320, 540),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };

            // Franja superior decorativa en la tarjeta
            Panel pnlFranja = new Panel
            {
                BackColor = Tema.Primario,
                Dock = DockStyle.Top,
                Height = 5
            };
            pnlFormulario.Controls.Add(pnlFranja);

            Label lblSubtitulo = new Label
            {
                Text = "Datos del Can",
                Font = Tema.Fuente(12F, FontStyle.Bold),
                ForeColor = Tema.TextoPrincipal,
                Location = new Point(20, 20),
                AutoSize = true
            };
            pnlFormulario.Controls.Add(lblSubtitulo);

            // Campo: Nombre
            Label lblNombre = new Label
            {
                Text = "Nombre del Perro:",
                ForeColor = Tema.TextoPrincipal,
                Location = new Point(20, 60),
                AutoSize = true
            };
            txtNombrePerro = new TextBox
            {
                Location = new Point(20, 85),
                Size = new Size(275, 28),
                Font = Tema.Fuente(10F)
            };

            // Campo: Tamaño (según CHECK de BD: Pequeño, Mediano, Grande)
            Label lblTamano = new Label
            {
                Text = "Tamaño:",
                ForeColor = Tema.TextoPrincipal,
                Location = new Point(20, 128),
                AutoSize = true
            };
            cmbTamano = new ComboBox
            {
                Location = new Point(20, 153),
                Size = new Size(275, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = Tema.Fuente(10F)
            };
            cmbTamano.Items.AddRange(new object[] { "Pequeño", "Mediano", "Grande" });
            cmbTamano.SelectedIndex = 0;
            cmbTamano.SelectedIndexChanged += CmbTamano_SelectedIndexChanged;

            // Etiqueta informativa de ración estándar
            lblRacionEstimada = new Label
            {
                Text = "Ración diaria asignada: 150 g (0.15 kg)",
                ForeColor = Tema.Secundario,
                Font = Tema.Fuente(9F, FontStyle.Bold),
                Location = new Point(20, 188),
                AutoSize = true
            };

            // Campo: Fecha de Ingreso
            Label lblFecha = new Label
            {
                Text = "Fecha de Ingreso:",
                ForeColor = Tema.TextoPrincipal,
                Location = new Point(20, 222),
                AutoSize = true
            };
            dtpFechaIngreso = new DateTimePicker
            {
                Location = new Point(20, 247),
                Size = new Size(275, 28),
                Format = DateTimePickerFormat.Short,
                Font = Tema.Fuente(10F)
            };

            // Botones de acción CRUD (paleta sincronizada con tema naranja)
            btnGuardar = CrearBoton("Guardar Registro", Tema.Secundario, Color.White, new Point(20, 310), new Size(275, 40));
            btnEditar = CrearBoton("Modificar Seleccionado", Tema.AzulAcero, Color.White, new Point(20, 360), new Size(275, 38));
            btnEliminar = CrearBoton("Desactivar Perro", Tema.Alerta, Color.White, new Point(20, 408), new Size(275, 38));
            btnLimpiar = CrearBoton("Limpiar Campos", Tema.Neutro, Tema.TextoPrincipal, new Point(20, 456), new Size(275, 35));

            btnLimpiar.Click += (s, e) => LimpiarFormulario();

            pnlFormulario.Controls.AddRange(new Control[] {
                lblNombre, txtNombrePerro,
                lblTamano, cmbTamano, lblRacionEstimada,
                lblFecha, dtpFechaIngreso,
                btnGuardar, btnEditar, btnEliminar, btnLimpiar
            });

            // ==========================================
            // PANEL DERECHO: TABLA DE PERROS REGISTRADOS
            // ==========================================
            Panel pnlTabla = new Panel
            {
                BackColor = Tema.Tarjeta,
                Padding = new Padding(10),
                Location = new Point(365, 65),
                Size = new Size(530, 540),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            dgvPerros = new DataGridView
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

            // Estilo de cabecera terracota/naranja (evita azul en columna ID seleccionada)
            Tema.HabilitarDobleBuffer(dgvPerros);
            dgvPerros.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
            dgvPerros.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvPerros.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Primario;
            dgvPerros.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            dgvPerros.ColumnHeadersDefaultCellStyle.Font = Tema.Fuente(10F, FontStyle.Bold);
            dgvPerros.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvPerros.ColumnHeadersHeight = 52;
            dgvPerros.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvPerros.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvPerros.ScrollBars = ScrollBars.Both;

            // Estilo de filas alternas y selección
            dgvPerros.AlternatingRowsDefaultCellStyle.BackColor = Tema.FilaAlterna;
            dgvPerros.DefaultCellStyle.SelectionBackColor = Tema.Oscuro ? Color.FromArgb(92, 45, 22) : Color.FromArgb(255, 237, 213);
            dgvPerros.DefaultCellStyle.SelectionForeColor = Tema.TextoPrincipal;

            // Columnas alineadas a la tabla Perro de MySQL
            dgvPerros.Columns.Add("id_perro", "ID");
            dgvPerros.Columns.Add("nombre", "Nombre");
            dgvPerros.Columns.Add("tamano", "Tamaño");
            dgvPerros.Columns.Add("racion", "Ración (g)");
            dgvPerros.Columns.Add("fecha_ingreso", "Fecha Ingreso");
            dgvPerros.Columns.Add("estado", "Estado");

            dgvPerros.Columns["id_perro"].FillWeight = 9;
            dgvPerros.Columns["id_perro"].MinimumWidth = 45;
            dgvPerros.Columns["nombre"].FillWeight = 23;
            dgvPerros.Columns["nombre"].MinimumWidth = 90;
            dgvPerros.Columns["tamano"].FillWeight = 16;
            dgvPerros.Columns["tamano"].MinimumWidth = 80;
            dgvPerros.Columns["racion"].FillWeight = 15;
            dgvPerros.Columns["racion"].MinimumWidth = 75;
            dgvPerros.Columns["fecha_ingreso"].FillWeight = 22;
            dgvPerros.Columns["fecha_ingreso"].MinimumWidth = 95;
            dgvPerros.Columns["estado"].FillWeight = 15;
            dgvPerros.Columns["estado"].MinimumWidth = 75;

            // Evento visual al hacer clic en una fila para pasar datos a los TextBox
            dgvPerros.CellClick += DgvPerros_CellClick;
            dgvPerros.SelectionChanged += (s, e) => ActualizarBotonEstado(EstadoSeleccionado());
            dgvPerros.CurrentCellChanged += (s, e) => ActualizarBotonEstado(EstadoSeleccionado());

            pnlTabla.Controls.Add(dgvPerros);

            this.Controls.Add(pnlFormulario);
            this.Controls.Add(pnlTabla);
        }

        private Button CrearBoton(string texto, Color fondo, Color textoColor, Point ubicacion, Size tamano)
        {
            Button btn = new Button
            {
                Text = texto,
                Location = ubicacion,
                Size = tamano,
                Font = Tema.Fuente(10F, FontStyle.Bold)
            };
            Tema.EstilizarBoton(btn, fondo, textoColor);
            return btn;
        }

        private void CmbTamano_SelectedIndexChanged(object? sender, EventArgs e)
        {
            switch (cmbTamano.SelectedItem?.ToString())
            {
                case "Pequeño":
                    lblRacionEstimada.Text = "Ración diaria asignada: 150 g (0.15 kg)";
                    break;
                case "Mediano":
                    lblRacionEstimada.Text = "Ración diaria asignada: 300 g (0.30 kg)";
                    break;
                case "Grande":
                    lblRacionEstimada.Text = "Ración diaria asignada: 500 g (0.50 kg)";
                    break;
            }
        }

        private void DgvPerros_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow fila = dgvPerros.Rows[e.RowIndex];
                txtNombrePerro.Text = fila.Cells["nombre"].Value?.ToString();
                cmbTamano.SelectedItem = fila.Cells["tamano"].Value?.ToString();
                if (DateTime.TryParse(fila.Cells["fecha_ingreso"].Value?.ToString(), out DateTime fecha))
                {
                    dtpFechaIngreso.Value = fecha;
                }
                ActualizarBotonEstado(EstadoSeleccionado());
            }
        }

        public void LimpiarFormulario()
        {
            txtNombrePerro.Clear();
            cmbTamano.SelectedIndex = 0;
            dtpFechaIngreso.Value = DateTime.Now;
            ActualizarBotonEstado(EstadoSeleccionado());
            txtNombrePerro.Focus();
        }

        private void ConectarEventos()
        {
            Validacion.ConfigurarSoloLetrasYEspacios(txtNombrePerro, 80);
            btnGuardar.Click += BtnGuardar_Click;
            btnEditar.Click += BtnEditar_Click;
            btnEliminar.Click += BtnEliminar_Click;
        }

        private static string RacionTexto(string tamano) => tamano switch
        {
            "Pequeño" => "150 g",
            "Mediano" => "300 g",
            "Grande" => "500 g",
            _ => ""
        };

        public async void CargarPerros()
        {
            int version = ++_cargaVersion;

            var resultado = await Task.Run(() =>
            {
                var lista = PerroService.Listar(out string error);
                return (lista, error);
            });

            if (IsDisposed || Disposing || version != _cargaVersion)
                return;

            if (resultado.error != "")
            {
                MessageBox.Show(resultado.error, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            dgvPerros.SuspendLayout();
            dgvPerros.Rows.Clear();
            foreach (var p in resultado.lista)
            {
                int idx = dgvPerros.Rows.Add(
                    p.IdPerro,
                    p.Nombre,
                    p.Tamano,
                    RacionTexto(p.Tamano),
                    p.FechaIngreso.ToString("dd/MM/yyyy"),
                    p.Activo ? "Activo" : "Inactivo");

                var fila = dgvPerros.Rows[idx];
                fila.Tag = p.Activo;
                if (!p.Activo)
                {
                    fila.DefaultCellStyle.ForeColor = Color.Gray;
                    fila.DefaultCellStyle.SelectionForeColor = Color.Gray;
                }
            }
            dgvPerros.ResumeLayout();
            ActualizarBotonEstado(EstadoSeleccionado());
        }

        private int? IdSeleccionado()
        {
            var valor = dgvPerros.CurrentRow?.Cells["id_perro"].Value;
            return valor == null ? null : Convert.ToInt32(valor);
        }

        private bool? EstadoSeleccionado()
        {
            var fila = dgvPerros.CurrentRow;
            if (fila == null)
                return null;
            if (fila.Tag is bool activo)
                return activo;
            string? estado = fila.Cells["estado"].Value?.ToString();
            return estado == null ? null : string.Equals(estado, "Activo", StringComparison.OrdinalIgnoreCase);
        }

        private void ActualizarBotonEstado(bool? activo)
        {
            if (activo == false)
            {
                btnEliminar.Text = "Reactivar Perro";
                Tema.EstilizarBoton(btnEliminar, Tema.Exito, Color.White);
            }
            else
            {
                btnEliminar.Text = "Desactivar Perro";
                Tema.EstilizarBoton(btnEliminar, Tema.Alerta, Color.White);
            }
        }

        private void BtnGuardar_Click(object? sender, EventArgs e)
        {
            string tamano = cmbTamano.SelectedItem?.ToString() ?? "";
            if (!PerroService.Registrar(txtNombrePerro.Text, tamano, dtpFechaIngreso.Value, out string error))
            {
                MessageBox.Show(error, "No se pudo guardar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show("Perro registrado correctamente.", "Listo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LimpiarFormulario();
            CargarPerros();
        }

        private void BtnEditar_Click(object? sender, EventArgs e)
        {
            int? id = IdSeleccionado();
            if (id == null)
            {
                MessageBox.Show("Seleccione un perro de la tabla.", "Modificar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string tamano = cmbTamano.SelectedItem?.ToString() ?? "";
            if (!PerroService.Modificar(id.Value, txtNombrePerro.Text, tamano, dtpFechaIngreso.Value, out string error))
            {
                MessageBox.Show(error, "No se pudo modificar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show("Datos actualizados.", "Listo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LimpiarFormulario();
            CargarPerros();
        }

        private void BtnEliminar_Click(object? sender, EventArgs e)
        {
            if (!Sesion.EsAdministrador)
            {
                MessageBox.Show(this, "No tiene permisos para cambiar el estado de los perros.", "Acceso denegado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? id = IdSeleccionado();
            bool? activoActual = EstadoSeleccionado();
            if (id == null || activoActual == null)
            {
                MessageBox.Show("Seleccione un perro de la tabla.", "Cambiar estado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool nuevoEstado = !activoActual.Value;
            string accion = nuevoEstado ? "reactivar" : "desactivar";
            string detalle = nuevoEstado
                ? "¿Desea reactivar este perro? Volverá a incluirse en el cálculo de raciones diarias."
                : "¿Desea desactivar este perro? Se conservará su historial y dejará de contarse en las raciones diarias.";

            var respuesta = MessageBox.Show(this, detalle, $"Confirmar {accion}",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes) return;

            if (!PerroService.CambiarEstado(id.Value, nuevoEstado, out string error))
            {
                MessageBox.Show(error, "No se pudo actualizar el estado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(
                this,
                nuevoEstado ? "Perro reactivado correctamente." : "Perro desactivado correctamente.",
                "Estado actualizado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            LimpiarFormulario();
            CargarPerros();
        }
    }
}