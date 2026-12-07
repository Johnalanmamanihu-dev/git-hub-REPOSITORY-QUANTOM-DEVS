using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using RefugioGamaliel.Logica;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Formularios;

/// <summary>
/// Ventana principal: menú lateral fijo (230 px) + contenedor donde se
/// incrustan los demás formularios. Solo interfaz, sin lógica de base de datos.
/// </summary>
public class FrmPrincipal : Form
{
    // ───────────── Controles públicos (para conectar MySQL) ─────────────
    public Panel pnlMenuLateral = null!;
    public Panel pnlLogo = null!;
    public Label lblTituloMenu = null!;
    public Button btnDashboard = null!;
    public Button btnPerros = null!;
    public Button btnDonaciones = null!;
    public Button btnInventario = null!;
    public Button btnAlimentacion = null!;
    public Button btnCerrarSesion = null!;
    public Button btnModoEcologico = null!;
    public Panel pnlContenedor = null!;

    private Form? _formularioActual;
    private Button? _botonActivo;
    private readonly UsuarioSesion? _usuarioActual;
    private readonly Dictionary<Type, Form> _cacheFormularios = new();
    private readonly Dictionary<Form, bool> _temaPorFormulario = new();

    /// <summary>True cuando el usuario eligió "Cerrar Sesión" (FrmLogin lo usa para volver a mostrarse).</summary>
    public bool CerrandoSesion { get; private set; }

    public FrmPrincipal() : this(Sesion.Actual)
    {
    }

    public FrmPrincipal(UsuarioSesion? usuario)
    {
        _usuarioActual = usuario ?? Sesion.Actual;
        if (usuario != null)
            Sesion.Actual = usuario;

        InicializarComponentes();
    }

    // ═════════════════════════ CONSTRUCCIÓN DE LA INTERFAZ ═════════════════════════
    private void InicializarComponentes()
    {
        SuspendLayout();

        // ───── Formulario ─────
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Tema.AplicarFormulario(this, "Refugio Gamaliel - Control de alimento y donaciones", 1150, 700);
        MinimumSize = new Size(1150, 720);

        // ───── Panel derecho: contenedor de formularios hijos ─────
        pnlContenedor = new PanelDobleBuffer
        {
            Dock = DockStyle.Fill,
            BackColor = Tema.Fondo
        };

        // ───── Panel lateral izquierdo (230 px) ─────
        pnlMenuLateral = new Panel
        {
            Dock = DockStyle.Left,
            Width = 230,
            BackColor = Tema.Primario
        };

        // Encabezado del menú: huella + título
        pnlLogo = new PanelDobleBuffer
        {
            Dock = DockStyle.Top,
            Height = 90,
            BackColor = Tema.Primario
        };
        pnlLogo.Paint += PintarLogo;

        lblTituloMenu = new Label
        {
            Text = "Refugio Gamaliel",
            AutoSize = false,
            Location = new Point(62, 0),
            Size = new Size(160, 90),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.Fuente(14f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent
        };
        pnlLogo.Controls.Add(lblTituloMenu);

        // Botones del menú (planos, ancho completo, texto a la izquierda)
        btnDashboard = Tema.BotonMenu("Dashboard");
        btnPerros = Tema.BotonMenu("Registro de Perros");
        btnDonaciones = Tema.BotonMenu("Donaciones");
        btnInventario = Tema.BotonMenu("Inventario");
        btnAlimentacion = Tema.BotonMenu("Alimentación");

        btnCerrarSesion = Tema.BotonMenu("Cerrar Sesión");
        btnCerrarSesion.Dock = DockStyle.Bottom;
        btnCerrarSesion.Height = 54;
        btnCerrarSesion.FlatAppearance.MouseOverBackColor = Tema.Alerta;
        btnCerrarSesion.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(Tema.Alerta, 0.1f);

        btnModoEcologico = Tema.BotonMenu(Tema.Oscuro ? "Modo Claro" : "Modo Ecológico");
        btnModoEcologico.Dock = DockStyle.Bottom;
        btnModoEcologico.Height = 54;
        btnModoEcologico.BackColor = Tema.Exito;
        btnModoEcologico.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(Tema.Exito, 0.1f);
        btnModoEcologico.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(Tema.Exito, 0.2f);

        btnDashboard.Click += btnDashboard_Click;
        btnModoEcologico.Click += btnModoEcologico_Click;
        btnPerros.Click += btnPerros_Click;
        btnDonaciones.Click += btnDonaciones_Click;
        btnInventario.Click += btnInventario_Click;
        btnAlimentacion.Click += btnAlimentacion_Click;
        btnCerrarSesion.Click += btnCerrarSesion_Click;
  

        pnlMenuLateral.Controls.AddRange(new Control[]
        {
            btnModoEcologico,
            btnCerrarSesion,
            btnAlimentacion,
            btnInventario,
            btnDonaciones,
            btnPerros,
            btnDashboard,
            pnlLogo
        });

        // ───── Composición del formulario ─────
        Controls.Add(pnlContenedor);   // Fill: se agrega primero
        Controls.Add(pnlMenuLateral);  // Left: se agrega después

        // Al abrir, aplica permisos por rol y carga la vista inicial permitida
        Load += FrmPrincipal_Load;

        ResumeLayout(false);
    }

    // ═════════════════════════ CONTROL DE ACCESO POR ROL ═════════════════════════

    private UsuarioSesion? UsuarioActivo => _usuarioActual ?? Sesion.Actual;
    private string RolActual => Sesion.NormalizarRol(UsuarioActivo?.Rol);
    private bool EsAdministrador => Sesion.EsRolAdministrador(RolActual);
    private bool EsEncargado => Sesion.EsRolEncargado(RolActual);

    /// <summary>
    /// Configura los botones visibles y habilitados del menú lateral según el rol del usuario autenticado.
    /// </summary>
    public void AplicarPermisosPorRol()
    {
        bool esAdmin = EsAdministrador;
        bool esEncargado = EsEncargado;

        if (UsuarioActivo is UsuarioSesion u && !string.IsNullOrEmpty(RolActual))
            Text = $"Refugio Gamaliel - Control de alimento y donaciones ({u.NombreCompleto} - {RolActual})";

        btnDashboard.Visible = esAdmin;
        btnDashboard.Enabled = esAdmin;

        btnDonaciones.Visible = esAdmin;
        btnDonaciones.Enabled = esAdmin;

        bool puedeOperarModulos = esAdmin || esEncargado;
        btnPerros.Visible = puedeOperarModulos;
        btnPerros.Enabled = puedeOperarModulos;

        btnInventario.Visible = puedeOperarModulos;
        btnInventario.Enabled = puedeOperarModulos;

        btnAlimentacion.Visible = puedeOperarModulos;
        btnAlimentacion.Enabled = puedeOperarModulos;

        btnModoEcologico.Visible = true;
        btnModoEcologico.Enabled = true;

        btnCerrarSesion.Visible = true;
        btnCerrarSesion.Enabled = true;

        if (_formularioActual != null && !_formularioActual.IsDisposed && !TienePermisoModulo(_formularioActual.GetType()))
        {
            _formularioActual.Hide();
            _formularioActual = null;
            _botonActivo = null;
        }
    }

    /// <summary>Indica si el usuario actual tiene permiso para abrir el tipo de formulario indicado.</summary>
    public bool TienePermisoModulo(Type tipoFormulario)
    {
        if (EsAdministrador)
            return true;

        if (EsEncargado)
        {
            return tipoFormulario == typeof(FrmPerros)
                || tipoFormulario == typeof(FrmAlimentacion)
                || tipoFormulario == typeof(FrmInventario);
        }

        return false;
    }

    private bool ValidarPermisoModulo(Type tipoFormulario)
    {
        if (TienePermisoModulo(tipoFormulario))
            return true;

        MessageBox.Show(
            this,
            "No tiene permisos para acceder a este módulo.",
            "Acceso denegado",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
        return false;
    }

    private void FrmPrincipal_Load(object? sender, EventArgs e)
    {
        AplicarPermisosPorRol();

        if (EsAdministrador)
        {
            btnDashboard.PerformClick();
        }
        else if (EsEncargado)
        {
            btnPerros.PerformClick();
        }
        else
        {
            MessageBox.Show(
                this,
                "Su usuario no tiene permisos asignados para acceder a los módulos del sistema.",
                "Acceso restringido",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    // ═════════════════════════ NAVEGACIÓN ═════════════════════════

    /// <summary>
    /// Muestra un formulario hijo reutilizando su instancia en caché para que el cambio
    /// de pestaña sea instantáneo y recargando sus datos en segundo plano sin congelar la UI.
    /// </summary>
    private void MostrarFormulario<T>(Func<T> crear) where T : Form
    {
        if (!ValidarPermisoModulo(typeof(T)))
            return;

        var tipo = typeof(T);
        if (!_cacheFormularios.TryGetValue(tipo, out var formHijo) || formHijo.IsDisposed)
        {
            formHijo = crear();
            formHijo.TopLevel = false;
            formHijo.FormBorderStyle = FormBorderStyle.None;
            formHijo.Dock = DockStyle.Fill;
            _cacheFormularios[tipo] = formHijo;
            _temaPorFormulario[formHijo] = false; // Los formularios se construyen inicialmente en modo claro
        }

        if (_formularioActual == formHijo)
            return;

        pnlContenedor.SuspendLayout();
        try
        {
            if (!_temaPorFormulario.TryGetValue(formHijo, out bool oscuroAplicado) || oscuroAplicado != Tema.Oscuro)
            {
                Tema.AplicarModo(formHijo);
                _temaPorFormulario[formHijo] = Tema.Oscuro;
            }

            if (formHijo.Parent != pnlContenedor)
                pnlContenedor.Controls.Add(formHijo);

            if (_formularioActual != null && !_formularioActual.IsDisposed)
                _formularioActual.Hide();

            _formularioActual = formHijo;
            formHijo.BringToFront();
            formHijo.Show();
        }
        finally
        {
            pnlContenedor.ResumeLayout(true);
        }

        RefrescarFormulario(formHijo);
    }

    /// <summary>
    /// Incrusta cualquier formulario externo dentro de pnlContenedor.
    /// </summary>
    public void AbrirFormularioHijo(Form formHijo)
    {
        if (formHijo == null)
            return;

        if (!ValidarPermisoModulo(formHijo.GetType()))
            return;

        pnlContenedor.SuspendLayout();
        try
        {
            if (_formularioActual != null && !_formularioActual.IsDisposed)
                _formularioActual.Hide();

            _formularioActual = formHijo;
            Tema.AplicarModo(formHijo);

            formHijo.TopLevel = false;
            formHijo.FormBorderStyle = FormBorderStyle.None;
            formHijo.Dock = DockStyle.Fill;

            pnlContenedor.Controls.Add(formHijo);
            formHijo.BringToFront();
            formHijo.Show();
        }
        finally
        {
            pnlContenedor.ResumeLayout(true);
        }
    }

    private static void RefrescarFormulario(Form form)
    {
        switch (form)
        {
            case FrmDashboard f:
                f.CargarDatos();
                break;
            case FrmPerros f:
                f.AplicarPermisosPorRol();
                f.CargarPerros();
                break;
            case FrmDonaciones f:
                f.CargarDatos();
                break;
            case FrmInventario f:
                f.AplicarPermisosPorRol();
                f.CargarDatos();
                break;
            case FrmAlimentacion f:
                f.CargarDatos();
                break;
        }
    }

    private void MarcarActivo(Button boton)
    {
        _botonActivo = boton;
        Tema.MarcarMenuActivo(boton, btnDashboard, btnPerros, btnDonaciones, btnInventario, btnAlimentacion);
    }

    // ═════════════════════════ EVENTOS DE LOS BOTONES ═════════════════════════

    private void btnDashboard_Click(object? sender, EventArgs e)
    {
        if (!ValidarPermisoModulo(typeof(FrmDashboard)))
            return;

        MarcarActivo(btnDashboard);
        MostrarFormulario(() => new FrmDashboard());
    }

    private void btnPerros_Click(object? sender, EventArgs e)
    {
        if (!ValidarPermisoModulo(typeof(FrmPerros)))
            return;

        MarcarActivo(btnPerros);
        MostrarFormulario(() => new FrmPerros());
    }

    private void btnDonaciones_Click(object? sender, EventArgs e)
    {
        if (!ValidarPermisoModulo(typeof(FrmDonaciones)))
            return;

        MarcarActivo(btnDonaciones);
        MostrarFormulario(() => new FrmDonaciones());
    }

    private void btnInventario_Click(object? sender, EventArgs e)
    {
        if (!ValidarPermisoModulo(typeof(FrmInventario)))
            return;

        MarcarActivo(btnInventario);
        MostrarFormulario(() => new FrmInventario());
    }

    private void btnAlimentacion_Click(object? sender, EventArgs e)
    {
        if (!ValidarPermisoModulo(typeof(FrmAlimentacion)))
            return;

        MarcarActivo(btnAlimentacion);
        MostrarFormulario(() => new FrmAlimentacion());
    }

    private void btnModoEcologico_Click(object? sender, EventArgs e)
    {
        Tema.CambiarModo();

        BackColor = Tema.Fondo;
        ForeColor = Tema.TextoPrincipal;
        pnlContenedor.BackColor = Tema.Fondo;
        Tema.AplicarModo(pnlMenuLateral);
        btnCerrarSesion.FlatAppearance.MouseOverBackColor = Tema.Alerta;
        btnCerrarSesion.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(Tema.Alerta, 0.1f);
        btnModoEcologico.Text = Tema.Oscuro ? "Modo Claro" : "Modo Ecológico";
        pnlLogo.Invalidate();

        if (_botonActivo != null)
            Tema.MarcarMenuActivo(_botonActivo, btnDashboard, btnPerros, btnDonaciones, btnInventario, btnAlimentacion);

        if (_formularioActual != null && !_formularioActual.IsDisposed)
        {
            Tema.AplicarModo(_formularioActual);
            _temaPorFormulario[_formularioActual] = Tema.Oscuro;
            _formularioActual.Invalidate(true);
        }
    }

    private void btnCerrarSesion_Click(object? sender, EventArgs e)
    {
        var respuesta = MessageBox.Show(this, "¿Desea cerrar la sesión?", "Cerrar sesión",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (respuesta != DialogResult.Yes)
            return;

        RefugioGamaliel.Logica.Sesion.Actual = null;
        CerrandoSesion = true;
        Close(); // FrmLogin detecta CerrandoSesion y vuelve a mostrarse
    }
    // ═════════════════════════ DIBUJO PERSONALIZADO ═════════════════════════

    private void PintarLogo(object? sender, PaintEventArgs e)
    {
        float k = DeviceDpi / 96f;
        float tam = 34f * k;
        DibujarHuella(e.Graphics, 18f * k, (pnlLogo.Height - tam) / 2f, tam, k);

        // Línea divisoria fina bajo el encabezado
        using var pen = new Pen(ControlPaint.Light(Tema.Primario, 0.2f));
        e.Graphics.DrawLine(pen, 16f * k, pnlLogo.Height - 1, pnlLogo.Width - 16f * k, pnlLogo.Height - 1);
    }

    private static void DibujarHuella(Graphics g, float x0, float y0, float tam, float k)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.White, 1.8f * k) { LineJoin = LineJoin.Round };

        // Almohadilla central
        g.DrawEllipse(pen, x0 + tam * 0.20f, y0 + tam * 0.50f, tam * 0.60f, tam * 0.46f);

        // Cuatro dedos
        float w = tam * 0.22f, h = tam * 0.30f;
        g.DrawEllipse(pen, x0, y0 + tam * 0.34f, w, h);
        g.DrawEllipse(pen, x0 + tam * 0.22f, y0 + tam * 0.06f, w, h);
        g.DrawEllipse(pen, x0 + tam * 0.56f, y0 + tam * 0.06f, w, h);
        g.DrawEllipse(pen, x0 + tam * 0.78f, y0 + tam * 0.34f, w, h);
    }

    // ═════════════════════════ CLASES AUXILIARES ═════════════════════════

    /// <summary>Panel sin parpadeo al repintar.</summary>
    private class PanelDobleBuffer : Panel
    {
        public PanelDobleBuffer()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    /// <summary>Formulario temporal que se muestra mientras el real no exista.</summary>
    private sealed class FrmPendiente : Form
    {
        public FrmPendiente(string nombre)
        {
            BackColor = Tema.Fondo;
            Controls.Add(new Label
            {
                Text = nombre + "\n\nEste formulario aún no ha sido creado.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Tema.Fuente(14f),
                ForeColor = Tema.TextoPrincipal
            });
        }
    }
}