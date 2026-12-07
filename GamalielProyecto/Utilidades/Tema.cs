using System.Drawing;
using System.Windows.Forms;

namespace RefugioGamaliel.Utilidades;

/// <summary>
/// Tema visual único del sistema. Todos los formularios usan estas
/// constantes y fábricas para mantener un estilo consistente.
/// Solo UI: no contiene lógica de base de datos.
/// </summary>
public static class Tema
{
    // ───────────── Modo de color ─────────────
    public static bool Oscuro { get; private set; }

    public static void CambiarModo() => Oscuro = !Oscuro;

    // ───────────── Paleta oficial (en armonía con Naranja Primario) ─────────────
    public static Color Primario => Oscuro ? Color.FromArgb(44, 22, 12) : Color.FromArgb(124, 45, 18);        // #7C2D12 terracota profundo (menú y headers)
    public static Color Secundario => Oscuro ? Color.FromArgb(249, 115, 22) : Color.FromArgb(234, 88, 12);   // #EA580C naranja acción principal
    public static Color AzulAcero => Oscuro ? Color.FromArgb(245, 158, 11) : Color.FromArgb(217, 119, 6);    // #D97706 ámbar tostado (edición / secundario)
    public static Color Fondo => Oscuro ? Color.FromArgb(28, 24, 21) : Color.FromArgb(253, 251, 247);        // #FDFBF7 marfil cálido / carbón cálido
    public static Color Tarjeta => Oscuro ? Color.FromArgb(41, 35, 31) : Color.White;
    public static Color TextoPrincipal => Oscuro ? Color.FromArgb(245, 240, 235) : Color.FromArgb(55, 42, 34); // #372A22 café oscuro cálido
    public static Color Exito => Color.FromArgb(21, 128, 61);                                                // #15803D verde bosque armónico
    public static Color Alerta => Color.FromArgb(220, 38, 38);                                               // #DC2626 rojo carmesí

    public static Color Borde => Oscuro ? Color.FromArgb(72, 62, 55) : Color.FromArgb(235, 224, 213);
    public static Color FilaAlterna => Oscuro ? Color.FromArgb(48, 41, 36) : Color.FromArgb(255, 249, 242);
    public static Color Neutro => Oscuro ? Color.FromArgb(68, 58, 52) : Color.FromArgb(242, 232, 222);

    // ───────────── Conversión claro <-> oscuro ─────────────
    private static readonly (Color Claro, Color Oscuro, bool SoloFondo)[] Pares =
    {
        (Color.FromArgb(253, 251, 247), Color.FromArgb(28, 24, 21), true),
        (Color.FromArgb(255, 255, 255), Color.FromArgb(41, 35, 31), true),
        (Color.FromArgb(124, 45, 18), Color.FromArgb(44, 22, 12), true),
        (Color.FromArgb(234, 88, 12), Color.FromArgb(249, 115, 22), true),
        (Color.FromArgb(217, 119, 6), Color.FromArgb(245, 158, 11), true),
        (Color.FromArgb(55, 42, 34), Color.FromArgb(245, 240, 235), false),
        (Color.FromArgb(235, 224, 213), Color.FromArgb(72, 62, 55), true),
        (Color.FromArgb(255, 249, 242), Color.FromArgb(48, 41, 36), true),
        (Color.FromArgb(254, 247, 238), Color.FromArgb(48, 41, 36), true),
        (Color.FromArgb(242, 232, 222), Color.FromArgb(68, 58, 52), true),
        (Color.FromArgb(255, 237, 213), Color.FromArgb(92, 45, 22), true),
        (Color.FromArgb(145, 130, 120), Color.FromArgb(180, 168, 158), false)
    };

    private static Color Convertir(Color color, bool esFondo)
    {
        int valor = color.ToArgb();
        foreach (var par in Pares)
        {
            if (par.SoloFondo && !esFondo)
                continue;
            if (valor == par.Claro.ToArgb() || valor == par.Oscuro.ToArgb())
                return Oscuro ? par.Oscuro : par.Claro;
        }
        return color;
    }

    /// <summary>Recorre el control y todos sus hijos adaptando los colores al modo actual.</summary>
    public static void AplicarModo(Control control)
    {
        if (control.BackColor != Color.Transparent)
        {
            var fondo = Convertir(control.BackColor, true);
            if (fondo.ToArgb() != control.BackColor.ToArgb())
            {
                control.BackColor = fondo;
                if (control is Button btn && btn.FlatStyle == FlatStyle.Flat)
                {
                    btn.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(fondo, 0.08f);
                    btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(fondo, 0.16f);
                }
            }
        }

        if (control is Label lbl)
        {
            int fg = lbl.ForeColor.ToArgb();
            if (fg == Color.FromArgb(124, 45, 18).ToArgb() || fg == Color.FromArgb(253, 186, 116).ToArgb())
                lbl.ForeColor = Oscuro ? Color.FromArgb(253, 186, 116) : Color.FromArgb(124, 45, 18);
            else if (fg == Color.FromArgb(234, 88, 12).ToArgb() || fg == Color.FromArgb(249, 115, 22).ToArgb())
                lbl.ForeColor = Secundario;
        }

        var texto = Convertir(control.ForeColor, false);
        if (Oscuro && control is not Button && texto.ToArgb() == Color.Black.ToArgb())
            texto = TextoPrincipal;
        if (texto.ToArgb() != control.ForeColor.ToArgb())
            control.ForeColor = texto;

        if (control is DataGridView grid)
            AplicarModoGrid(grid);

        foreach (Control hijo in control.Controls)
            AplicarModo(hijo);
    }

    private static void AplicarModoGrid(DataGridView grid)
    {
        grid.BackgroundColor = Convertir(grid.BackgroundColor, true);
        grid.GridColor = Convertir(grid.GridColor, true);

        foreach (var estilo in new[]
        {
            grid.DefaultCellStyle,
            grid.AlternatingRowsDefaultCellStyle,
            grid.ColumnHeadersDefaultCellStyle
        })
        {
            estilo.BackColor = Convertir(estilo.BackColor, true);
            estilo.SelectionBackColor = Convertir(estilo.SelectionBackColor, true);
            estilo.ForeColor = Convertir(estilo.ForeColor, false);
            estilo.SelectionForeColor = Convertir(estilo.SelectionForeColor, false);
        }

        if (Oscuro)
        {
            var celdas = grid.DefaultCellStyle;
            if (celdas.BackColor.IsEmpty)
                celdas.BackColor = Tarjeta;
            if (celdas.ForeColor.IsEmpty || celdas.ForeColor.ToArgb() == Color.Black.ToArgb())
                celdas.ForeColor = TextoPrincipal;
            if (celdas.SelectionForeColor.IsEmpty)
                celdas.SelectionForeColor = TextoPrincipal;
        }
    }

    // ───────────── Tipografía (solo Segoe UI) ─────────────
    public const string NombreFuente = "Segoe UI";

    public static Font Fuente(float tamaño = 10f, FontStyle estilo = FontStyle.Regular)
        => new Font(NombreFuente, tamaño, estilo, GraphicsUnit.Point);

    // ───────────── Formulario base ─────────────
    /// <summary>Aplica fondo, fuente y color de texto a un formulario.</summary>
    public static void AplicarFormulario(Form form, string titulo, int ancho, int alto)
    {
        form.Text = titulo;
        form.ClientSize = new Size(ancho, alto);
        form.BackColor = Fondo;
        form.ForeColor = TextoPrincipal;
        form.Font = Fuente(10f);
        form.StartPosition = FormStartPosition.CenterScreen;
    }

    // ───────────── Labels ─────────────
    public static Label CrearLabel(string texto, float tamaño = 10f, bool negrita = false, Color? color = null)
    {
        return new Label
        {
            Text = texto,
            AutoSize = true,
            Font = Fuente(tamaño, negrita ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color ?? TextoPrincipal,
            BackColor = Color.Transparent
        };
    }

    public static Label CrearTitulo(string texto) => CrearLabel(texto, 18f, true);
    public static Label CrearSubtitulo(string texto) => CrearLabel(texto, 11f, false, Color.FromArgb(55, 42, 34));

    // ───────────── Paneles / tarjetas ─────────────
    public static Panel CrearTarjeta(int ancho, int alto)
    {
        var panel = new Panel
        {
            Size = new Size(ancho, alto),
            BackColor = Tarjeta,
            Padding = new Padding(16)
        };
        panel.Paint += (s, e) =>
        {
            using var pen = new Pen(Borde);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    // ───────────── Botones ─────────────
    /// <summary>Aplica estilo plano uniforme con efecto hover y clic sincronizado con el tema.</summary>
    public static void EstilizarBoton(Button btn, Color fondo, Color? texto = null)
    {
        btn.BackColor = fondo;
        btn.ForeColor = texto ?? Color.White;
        btn.FlatStyle = FlatStyle.Flat;
        btn.Cursor = Cursors.Hand;
        btn.UseVisualStyleBackColor = false;
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(fondo, 0.08f);
        btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(fondo, 0.16f);
    }

    private static Button CrearBoton(string texto, Color fondo, int ancho, int alto, Color? textoColor = null)
    {
        var btn = new Button
        {
            Text = texto,
            Size = new Size(ancho, alto),
            Font = Fuente(10f, FontStyle.Bold)
        };
        EstilizarBoton(btn, fondo, textoColor);
        return btn;
    }

    /// <summary>Botón de acción principal (naranja vibrante).</summary>
    public static Button BotonPrincipal(string texto, int ancho = 150, int alto = 38)
        => CrearBoton(texto, Secundario, ancho, alto);

    /// <summary>Botón de edición / actualización (ámbar tostado).</summary>
    public static Button BotonSecundario(string texto, int ancho = 150, int alto = 38)
        => CrearBoton(texto, AzulAcero, ancho, alto);

    /// <summary>Botón de confirmación / guardado (verde bosque).</summary>
    public static Button BotonExito(string texto, int ancho = 150, int alto = 38)
        => CrearBoton(texto, Exito, ancho, alto);

    /// <summary>Botón de acción destructiva (rojo carmesí).</summary>
    public static Button BotonPeligro(string texto, int ancho = 150, int alto = 38)
        => CrearBoton(texto, Alerta, ancho, alto);

    /// <summary>Botón neutro (arena cálido) para acciones secundarias: Cancelar, Limpiar, etc.</summary>
    public static Button BotonNeutro(string texto, int ancho = 150, int alto = 38)
        => CrearBoton(texto, Neutro, ancho, alto, TextoPrincipal);

    /// <summary>Botón del menú lateral.</summary>
    public static Button BotonMenu(string texto)
    {
        var btn = new Button
        {
            Text = "   " + texto,
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = Primario,
            ForeColor = Color.White,
            Font = Fuente(11f),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(Primario, 0.15f);
        btn.FlatAppearance.MouseDownBackColor = ControlPaint.Light(Primario, 0.25f);
        return btn;
    }

    /// <summary>Resalta el botón de menú activo y restaura el resto.</summary>
    public static void MarcarMenuActivo(Button activo, params Button[] todos)
    {
        foreach (var b in todos)
        {
            b.BackColor = Primario;
            b.Font = Fuente(11f);
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(Primario, 0.15f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Light(Primario, 0.25f);
        }
        activo.BackColor = ControlPaint.Light(Primario, 0.2f);
        activo.Font = Fuente(11f, FontStyle.Bold);
        activo.FlatAppearance.MouseOverBackColor = ControlPaint.Light(Primario, 0.25f);
        activo.FlatAppearance.MouseDownBackColor = ControlPaint.Light(Primario, 0.3f);
    }

    // ───────────── Campos de entrada ─────────────
    public static TextBox CrearTextBox(int ancho = 240)
    {
        return new TextBox
        {
            Width = ancho,
            Font = Fuente(10.5f),
            ForeColor = TextoPrincipal,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    public static ComboBox CrearComboBox(int ancho = 240)
    {
        return new ComboBox
        {
            Width = ancho,
            Font = Fuente(10.5f),
            ForeColor = TextoPrincipal,
            BackColor = Color.White,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat
        };
    }

    public static NumericUpDown CrearNumerico(int ancho = 120, decimal max = 100000, int decimales = 0)
    {
        return new NumericUpDown
        {
            Width = ancho,
            Font = Fuente(10.5f),
            ForeColor = TextoPrincipal,
            Maximum = max,
            DecimalPlaces = decimales
        };
    }

    public static DateTimePicker CrearFecha(int ancho = 160)
    {
        return new DateTimePicker
        {
            Width = ancho,
            Font = Fuente(10.5f),
            Format = DateTimePickerFormat.Short
        };
    }

    // ───────────── DataGridView ─────────────
    /// <summary>Activa DoubleBuffered en controles (como DataGridView) para evitar parpadeo y lentitud al renderizar.</summary>
    public static void HabilitarDobleBuffer(Control control)
    {
        typeof(Control).GetProperty("DoubleBuffered",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(control, true, null);
    }

    public static void EstilizarGrid(DataGridView grid)
    {
        HabilitarDobleBuffer(grid);
        grid.BackgroundColor = Tarjeta;
        grid.BorderStyle = BorderStyle.None;
        grid.GridColor = Borde;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.EnableHeadersVisualStyles = false;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        grid.ScrollBars = ScrollBars.Both;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 52;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        grid.RowTemplate.Height = 40;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Primario,
            ForeColor = Color.White,
            Font = Fuente(10f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0),
            SelectionBackColor = Primario,
            SelectionForeColor = Color.White
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Tarjeta,
            ForeColor = TextoPrincipal,
            Font = Fuente(10f),
            Padding = new Padding(8, 0, 0, 0),
            SelectionBackColor = Oscuro ? Color.FromArgb(92, 45, 22) : Color.FromArgb(255, 237, 213),
            SelectionForeColor = TextoPrincipal
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = FilaAlterna
        };
    }

    // ───────────── Alertas visuales ─────────────
    /// <summary>Etiqueta tipo "chip" para estados (ej. días de reserva, alerta de stock bajo).</summary>
    public static Label CrearChip(string texto, bool critico)
    {
        return new Label
        {
            Text = texto,
            AutoSize = false,
            Size = new Size(160, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Fuente(10f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = critico ? Alerta : Exito
        };
    }
}