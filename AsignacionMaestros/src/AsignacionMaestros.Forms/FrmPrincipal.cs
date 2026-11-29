using AsignacionMaestros.Core;
using AsignacionMaestros.Forms.Datos;

namespace AsignacionMaestros.Forms;

public sealed class FrmPrincipal : Form
{
    private readonly Repositorio _repo;

    // ---------- Colores del diseño ----------
    private static readonly Color ColFondo = Color.FromArgb(227, 237, 247);
    private static readonly Color ColLateral = Color.FromArgb(185, 205, 224);
    private static readonly Color ColAreaTarjetas = Color.FromArgb(214, 228, 242);
    private static readonly Color ColTexto = Color.FromArgb(35, 55, 80);
    private static readonly Color ColSeleccion = Color.FromArgb(255, 248, 220);

    // Color personalizado al seleccionar o pasar el mouse por el menú lateral
    private static readonly Color ColMenuSeleccion = Color.FromArgb(150, 185, 225);

    // ---------- 4 Paneles principales (adaptables al redimensionar) ----------
    private readonly Panel _pnlBotones = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(0, 68),
        BackColor = ColFondo,
        Padding = new Padding(10, 8, 10, 10)
    };

    private readonly Panel _pnlFiltros = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        MinimumSize = new Size(0, 112),
        BackColor = Color.FromArgb(236, 243, 250),
        Padding = new Padding(14, 10, 14, 14)
    };

    private readonly Panel _pnlResumen = new()
    {
        Dock = DockStyle.Bottom,
        Height = 125,
        MinimumSize = new Size(0, 125),
        BackColor = Color.White,
        Padding = new Padding(15, 10, 15, 14)
    };

    private readonly Panel _pnlTarjetas = new()
    {
        Dock = DockStyle.Fill,
        BackColor = ColAreaTarjetas,
        Padding = new Padding(10)
    };

    // ---------- Menú lateral desplegable con Hover y Timer ----------
    private readonly MenuStrip _menuLateral = new()
    {
        Dock = DockStyle.Left,
        LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow,
        AutoSize = false,
        Width = 60,
        BackColor = ColLateral,
        Padding = new Padding(8, 18, 8, 8),
        Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        ForeColor = ColTexto,
        ShowItemToolTips = true
    };
    private readonly System.Windows.Forms.Timer _timerMenu = new() { Interval = 16 };
    private bool _deseadoExpandido = false;
    private const int AnchoMenuAbierto = 250;
    private const int AnchoMenuCerrado = 60;
    private const int VelocidadDeslizamiento = 35;

    private ToolStripMenuItem _menuMaestros = null!;
    private ToolStripMenuItem _menuRegistros = null!;

    private ToolStripMenuItem _menuCreditos = null!;

    // ---------- Controles de Periodo y Filtros ----------
    private readonly ComboBox _cmbPeriodo = CrearComboFiltro(155);
    private readonly ComboBox _cmbFiltroMaestro = CrearComboFiltro(225);
    private readonly ComboBox _cmbFiltroMateria = CrearComboFiltro(205);
    private readonly ComboBox _cmbFiltroPaquete = CrearComboFiltro(105);
    private readonly ComboBox _cmbFiltroHora = CrearComboFiltro(105);
    private readonly ComboBox _cmbFiltroEstado = CrearComboFiltro(125);
    private readonly Button _btnLimpiarFiltros = new()
    {
        Text = "✖ Limpiar filtros",
        AutoSize = true,
        MinimumSize = new Size(135, 32),
        BackColor = Color.White,
        ForeColor = ColTexto,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        Margin = new Padding(4, 4, 0, 8),
        Cursor = Cursors.Hand,
    };

    // ---------- Botones superiores con Emojis y Letra Blanca ----------
    private readonly Button _btnAsignar = Boton("⚡", "Asignar automáticamente", Color.FromArgb(224, 181, 101));
    private readonly Button _btnReoptimizar = Boton("🔄", "Reoptimizar todo", Color.FromArgb(91, 181, 154));
    private readonly Button _btnCambiar = Boton("👤", "Asignar maestro", Color.FromArgb(91, 127, 163));
    private readonly Button _btnLimpiar = Boton("🗑", "Reiniciar todo", Color.FromArgb(229, 83, 75));
    private readonly Button _btnRecargar = Boton("🔃", "Recarga", Color.FromArgb(122, 122, 122));

    private FlowLayoutPanel? _flowBotones;
    private FlowLayoutPanel? _flowFiltros;

    // ---------- Totales ----------
    private readonly Label _lblTotal = Cifra();
    private readonly Label _lblAsignados = Cifra();
    private readonly Label _lblPendientes = Cifra();

    private readonly FlowLayoutPanel _flowTarjetas = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        WrapContents = true,
        BackColor = ColAreaTarjetas,
    };
    private readonly ToolTip _tip = new()
    {
        InitialDelay = 120,
        ReshowDelay = 80,
        AutoPopDelay = 12000
    };

    private List<Slot> _slots = new();
    private List<Maestro> _maestros = new();
    private bool _cargando;
    private int? _idSeleccionado;

    private sealed record InfoBoton(string Emoji, string TextoCompleto);

    private sealed record FiltroMaestroItem(int? Id, string Texto)
    {
        public override string ToString() => Texto;
    }

    public FrmPrincipal(Repositorio repo)
    {
        _repo = repo;
        Text = "Asignación de maestros";
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1710, 1500);
        MinimumSize = new Size(1024, 620);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ColFondo;
        Font = new Font("Segoe UI", 10f);
        _btnCambiar.Enabled = false;
        _btnCambiar.ForeColor = Color.White;
        _btnLimpiarFiltros.FlatAppearance.BorderColor = Color.FromArgb(180, 195, 210);

        // Aplicar renderizador personalizado para cambiar el color al seleccionar en el menú
        _menuLateral.Renderer = new MenuColorRenderer(ColMenuSeleccion);

        ConfigurarMenuLateral();
        ConfigurarPanelBotones();
        ConfigurarPanelFiltros();
        ConfigurarPanelTarjetas();
        ConfigurarPanelResumen();

        // Orden de acoplamiento (Dock): Fill -> Bottom -> Top -> Left
        Controls.Add(_pnlTarjetas);
        Controls.Add(_pnlResumen);
        Controls.Add(_pnlFiltros);
        Controls.Add(_pnlBotones);
        Controls.Add(_menuLateral);
        MainMenuStrip = _menuLateral;

        // ----- Eventos generales -----
        Load += (_, _) =>
        {
            CargarPeriodos();
            ActualizarBotonesResponsivos();
            AjustarFiltrosResponsivos();
        };
        Shown += (_, _) =>
        {
            ActualizarBotonesResponsivos();
            AjustarFiltrosResponsivos();
        };
        Resize += (_, _) =>
        {
            _flowTarjetas.PerformLayout();
            ActualizarBotonesResponsivos();
            AjustarFiltrosResponsivos();
        };
        _cmbPeriodo.SelectedIndexChanged += (_, _) => { if (!_cargando) Recargar(); };

        _cmbFiltroMaestro.SelectedIndexChanged += (_, _) => { if (!_cargando) MostrarSlots(); };
        _cmbFiltroMateria.SelectedIndexChanged += (_, _) => { if (!_cargando) MostrarSlots(); };
        _cmbFiltroPaquete.SelectedIndexChanged += (_, _) => { if (!_cargando) MostrarSlots(); };
        _cmbFiltroHora.SelectedIndexChanged += (_, _) => { if (!_cargando) MostrarSlots(); };
        _cmbFiltroEstado.SelectedIndexChanged += (_, _) => { if (!_cargando) MostrarSlots(); };
        _btnLimpiarFiltros.Click += (_, _) => ReiniciarFiltros();

        _btnRecargar.Click += (_, _) => Recargar();
        _btnAsignar.Click += (_, _) => Ejecutar(ModoAsignacion.Conservador);
        _btnReoptimizar.Click += (_, _) => Ejecutar(ModoAsignacion.Reoptimizar);
        _btnCambiar.Click += (_, _) => CambiarManual();
        _btnLimpiar.Click += (_, _) => Limpiar();

        _btnCambiar.EnabledChanged += (_, _) => _btnCambiar.ForeColor = Color.White;

        // ----- Eventos de Hover y Timer para el menú lateral -----
        _menuLateral.MouseEnter += (_, _) => ExpandirMenu();
        _menuLateral.MouseLeave += (_, _) => EvaluarCierreMenu();

        _timerMenu.Tick += (_, _) =>
        {
            if (_deseadoExpandido)
            {
                if (_menuLateral.Width < AnchoMenuAbierto)
                {
                    int nuevoAncho = Math.Min(AnchoMenuAbierto, _menuLateral.Width + VelocidadDeslizamiento);
                    ActualizarAnchoYTextosMenu(nuevoAncho, nuevoAncho >= AnchoMenuAbierto - 40);
                }
                else
                {
                    ActualizarAnchoYTextosMenu(AnchoMenuAbierto, true);
                    _timerMenu.Stop();
                }
            }
            else
            {
                if (_menuLateral.Width > AnchoMenuCerrado)
                {
                    int nuevoAncho = Math.Max(AnchoMenuCerrado, _menuLateral.Width - VelocidadDeslizamiento);
                    ActualizarAnchoYTextosMenu(nuevoAncho, false);
                }
                else
                {
                    ActualizarAnchoYTextosMenu(AnchoMenuCerrado, false);
                    _timerMenu.Stop();
                }
            }
        };
    }

    // ---------- Control de animación Hover del MenuStrip ----------
    private void ExpandirMenu()
    {
        if (_deseadoExpandido && _menuLateral.Width >= AnchoMenuAbierto) return;
        _deseadoExpandido = true;
        _timerMenu.Start();
    }

    private void EvaluarCierreMenu()
    {
        if (_menuMaestros.DropDown.Visible || _menuRegistros.DropDown.Visible)
            return;

        var posLocal = _menuLateral.PointToClient(Cursor.Position);
        if (!_menuLateral.ClientRectangle.Contains(posLocal))
        {
            _deseadoExpandido = false;
            _timerMenu.Start();
        }
    }

    private void ActualizarAnchoYTextosMenu(int anchoActual, bool mostrarTexto)
    {
        _menuLateral.SuspendLayout();
        _menuLateral.Width = anchoActual;
        int anchoItem = Math.Max(44, anchoActual - 16);

        foreach (ToolStripItem item in _menuLateral.Items)
            item.Width = anchoItem;

        string textoMaestros = mostrarTexto ? "👤  Maestros  ▾" : "👤";
        string textoRegistros = mostrarTexto ? "✏  Registros  ▾" : "✏";
        string textoCreditos = mostrarTexto ? "ℹ  Créditos" : "ℹ";
        if (_menuCreditos.Text != textoCreditos) _menuCreditos.Text = textoCreditos;
        if (_menuMaestros.Text != textoMaestros) _menuMaestros.Text = textoMaestros;
        if (_menuRegistros.Text != textoRegistros) _menuRegistros.Text = textoRegistros;
        _menuLateral.ResumeLayout(false);
    }

    // ---------- Botones superiores (siempre grandes con texto completo) ----------
    private void ActualizarBotonesResponsivos()
    {
        if (_flowBotones is null) return;

        var botones = new[] { _btnAsignar, _btnReoptimizar, _btnCambiar, _btnLimpiar, _btnRecargar };
        int anchoDisponible = Math.Max(200, _pnlBotones.ClientSize.Width - _pnlBotones.Padding.Horizontal);

        _flowBotones.SuspendLayout();
        _flowBotones.MaximumSize = new Size(anchoDisponible, 0);
        foreach (var btn in botones)
        {
            if (btn.Tag is not InfoBoton info) continue;

            btn.AutoSize = true;
            btn.MinimumSize = new Size(155, 42);
            btn.MaximumSize = Size.Empty;
            btn.Text = $"{info.Emoji}  {info.TextoCompleto}";
            _tip.SetToolTip(btn, info.TextoCompleto);
            btn.ForeColor = Color.White;
        }
        _flowBotones.ResumeLayout();
    }

    // ---------- Filtros adaptativos al ancho disponible ----------
    private void AjustarFiltrosResponsivos()
    {
        if (_flowFiltros is null) return;

        int anchoDisponible = Math.Max(0, _pnlFiltros.ClientSize.Width - _pnlFiltros.Padding.Horizontal);
        int anchoExtra = Math.Max(0, (anchoDisponible - 1150) / 3);
        int extraLimitado = Math.Min(anchoExtra, 90);

        _flowFiltros.SuspendLayout();
        _flowFiltros.MaximumSize = new Size(Math.Max(200, anchoDisponible), 0);
        _cmbPeriodo.Width = 155 + Math.Min(extraLimitado / 2, 40);
        _cmbFiltroMaestro.Width = 225 + extraLimitado;
        _cmbFiltroMateria.Width = 205 + extraLimitado;
        _cmbFiltroPaquete.Width = 105 + Math.Min(extraLimitado / 3, 25);
        _cmbFiltroHora.Width = 105 + Math.Min(extraLimitado / 3, 25);
        _cmbFiltroEstado.Width = 125 + Math.Min(extraLimitado / 3, 30);
        _flowFiltros.ResumeLayout();
    }

    // ---------- Configuración de cada Panel y MenuStrip ----------
    private void ConfigurarMenuLateral()
    {
        _menuMaestros = new ToolStripMenuItem("👤")
        {
            AutoSize = false,
            Size = new Size(44, 42),
            BackColor = Color.Transparent,
            ForeColor = ColTexto,
            Margin = new Padding(0, 15, 0, 15),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var subVerMaestros = new ToolStripMenuItem("📋  Ver disponibilidad", null, (_, _) => VerDisponibilidad());
        _menuMaestros.DropDownItems.Add(subVerMaestros);
        var subGestionar = new ToolStripMenuItem("⚙  Gestionar maestros", null, (_, _) => GestionarMaestros());
        _menuMaestros.DropDownItems.Add(subGestionar);
        _menuMaestros.MouseEnter += (_, _) => ExpandirMenu();
        _menuMaestros.DropDownClosed += (_, _) => EvaluarCierreMenu();

        _menuRegistros = new ToolStripMenuItem("✏")
        {
            AutoSize = false,
            Size = new Size(44, 42),
            BackColor = Color.Transparent,
            ForeColor = ColTexto,
            Margin = new Padding(0, 15, 0, 15),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var subEditarRegistro = new ToolStripMenuItem("🔄  Editar registro seleccionado", null, (_, _) => CambiarManual());
        var subReiniciarTodo = new ToolStripMenuItem("🗑  Reiniciar periodo", null, (_, _) => Limpiar());
        _menuRegistros.DropDownItems.Add(subEditarRegistro);
        var subBitacora = new ToolStripMenuItem("📜  Ver bitácora", null, (_, _) => VerBitacora());
        _menuRegistros.DropDownItems.Add(subBitacora);
        var subCarga = new ToolStripMenuItem("📊  Carga por maestro", null, (_, _) => VerCarga());
        _menuMaestros.DropDownItems.Add(subCarga);
        var subHorario = new ToolStripMenuItem("🗓  Horario por maestro", null, (_, _) => VerHorarioMaestro());
        _menuMaestros.DropDownItems.Add(subHorario);
        _menuRegistros.DropDownItems.Add(new ToolStripSeparator());
        _menuRegistros.DropDownItems.Add(subReiniciarTodo);
        _menuRegistros.MouseEnter += (_, _) => ExpandirMenu();
        _menuRegistros.DropDownClosed += (_, _) => EvaluarCierreMenu();
        _menuCreditos = new ToolStripMenuItem("ℹ")
        {
            AutoSize = false,
            Size = new Size(44, 42),
            BackColor = Color.Transparent,
            ForeColor = ColTexto,
            Margin = new Padding(0, 15, 0, 15),
            TextAlign = ContentAlignment.MiddleLeft,
            Alignment = ToolStripItemAlignment.Right,   // en un menú vertical, queda hasta abajo
        };
        _menuCreditos.Click += (_, _) => MostrarCreditos();
        _menuCreditos.MouseEnter += (_, _) => ExpandirMenu();
        _menuLateral.Items.Add(_menuMaestros);
        _menuLateral.Items.Add(_menuRegistros);
        _menuLateral.Items.Add(_menuCreditos);
    }

    private void ConfigurarPanelBotones()
    {
        _flowBotones = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            AutoScroll = false
        };
        _flowBotones.SizeChanged += (_, _) => ActualizarBotonesResponsivos();
        _flowBotones.Controls.AddRange(new Control[] { _btnAsignar, _btnReoptimizar, _btnCambiar, _btnLimpiar, _btnRecargar });
        _pnlBotones.Controls.Clear();
        _pnlBotones.Controls.Add(_flowBotones);
        ActualizarBotonesResponsivos();
    }

    private void ConfigurarPanelFiltros()
    {
        _flowFiltros = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            AutoScroll = false
        };
        _flowFiltros.SizeChanged += (_, _) => AjustarFiltrosResponsivos();

        _flowFiltros.Controls.Add(CrearGrupoFiltro("Periodo:", _cmbPeriodo));
        _flowFiltros.Controls.Add(CrearSeparadorFiltro());
        _flowFiltros.Controls.Add(CrearGrupoFiltro("Maestro:", _cmbFiltroMaestro));
        _flowFiltros.Controls.Add(CrearGrupoFiltro("Materia:", _cmbFiltroMateria));
        _flowFiltros.Controls.Add(CrearGrupoFiltro("Paquete:", _cmbFiltroPaquete));
        _flowFiltros.Controls.Add(CrearGrupoFiltro("Hora:", _cmbFiltroHora));
        _flowFiltros.Controls.Add(CrearGrupoFiltro("Estado:", _cmbFiltroEstado));
        _flowFiltros.Controls.Add(_btnLimpiarFiltros);

        _pnlFiltros.Controls.Clear();
        _pnlFiltros.Controls.Add(_flowFiltros);
        AjustarFiltrosResponsivos();
    }

    private void ConfigurarPanelTarjetas()
    {
        _pnlTarjetas.Controls.Add(_flowTarjetas);
    }

    private void ConfigurarPanelResumen()
    {
        var tablaTotales = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            BackColor = Color.White,
        };
        for (var i = 0; i < 3; i++)
            tablaTotales.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));

        tablaTotales.Controls.Add(BloqueTotal("Slots mostrados", _lblTotal), 0, 0);
        tablaTotales.Controls.Add(BloqueTotal("Asignados", _lblAsignados), 1, 0);
        tablaTotales.Controls.Add(BloqueTotal("Pendientes", _lblPendientes), 2, 0);

        _pnlResumen.Controls.Add(tablaTotales);
    }

    private PeriodoItem? PeriodoActual => _cmbPeriodo.SelectedItem as PeriodoItem;

    // ---------- Fábricas de controles ----------
    private static ComboBox CrearComboFiltro(int ancho) => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = ancho,
        Font = new Font("Segoe UI", 9.5f),
        Margin = new Padding(0, 2, 0, 2)
    };

    private static FlowLayoutPanel CrearGrupoFiltro(string etiqueta, ComboBox combo)
    {
        var grupo = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0, 4, 18, 8)
        };

        grupo.Controls.Add(new Label
        {
            Text = etiqueta,
            AutoSize = true,
            Margin = new Padding(0, 6, 6, 0),
            ForeColor = ColTexto,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        });

        grupo.Controls.Add(combo);
        return grupo;
    }

    private static Label CrearSeparadorFiltro() => new()
    {
        Text = "|",
        AutoSize = true,
        Margin = new Padding(0, 9, 14, 8),
        ForeColor = Color.FromArgb(150, 170, 190),
        Font = new Font("Segoe UI", 11f)
    };

    private static Button Boton(string emoji, string textoCompleto, Color color)
    {
        var b = new Button
        {
            Text = $"{emoji}  {textoCompleto}",
            Tag = new InfoBoton(emoji, textoCompleto),
            AutoSize = true,
            MinimumSize = new Size(155, 42),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Margin = new Padding(10, 6, 10, 6),
            Cursor = Cursors.Hand,
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Label Cifra() => new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 14f, FontStyle.Bold),
        ForeColor = ColTexto,
        Text = "0",
        Margin = new Padding(0, 4, 0, 6)
    };

    private static Control BloqueTotal(string titulo, Label cifra)
    {
        var p = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 8)
        };
        p.Controls.Add(new Label
        {
            Text = titulo,
            AutoSize = true,
            ForeColor = ColTexto,
            Font = new Font("Segoe UI", 9.5f),
            Margin = new Padding(0, 0, 0, 2)
        });
        p.Controls.Add(cifra);
        return p;
    }

    // ---------- Tarjetas ----------
    private Panel CrearTarjeta(Slot s)
    {
        var card = new Panel
        {
            Size = new Size(356, 285),
            Margin = new Padding(10),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Tag = s.Id,
        };

        var lblHora = new Label
        {
            Text = $"🕗  {s.Hora}",
            Location = new Point(14, 12),
            Size = new Size(326, 46),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            ForeColor = ColTexto,
        };
        card.Controls.Add(lblHora);

        Fila(card, "Paquete", $"{s.Paquete}", 68);
        Fila(card, "Materia", $"{s.Materia}", 108);
        Fila(card, "Maestro", s.IdMaestro is null ? "Pendiente" : NombreMaestro(s.IdMaestro), 148);

        var lblEstado = new Label
        {
            Text = "Estado",
            Location = new Point(14, 200),
            Size = new Size(112, 34),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = ColTexto,
        };
        card.Controls.Add(lblEstado);

        var (textoEstado, fondoEstado, letraEstado) = s.Estado switch
        {
            EstadoSlot.Asignado => ("✔ Asignado", Color.FromArgb(102, 204, 110), Color.Black),
            EstadoSlot.Fijo => ("📌 Fijo", Color.FromArgb(150, 185, 225), Color.Black),
            _ => ("⏳ Pendiente", Color.FromArgb(224, 181, 101), Color.Black),
        };

        var pill = new Label
        {
            Text = textoEstado,
            Location = new Point(130, 198),
            Size = new Size(165, 36),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = fondoEstado,
            ForeColor = letraEstado,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = s.Estado == EstadoSlot.Pendiente ? Cursors.Hand : Cursors.Default
        };
        card.Controls.Add(pill);

        if (s.Estado == EstadoSlot.Pendiente)
        {
            string avisoMotivo = !string.IsNullOrWhiteSpace(s.Motivo)
                ? $"Motivo: {s.Motivo}"
                : "Motivo: Sin motivo especificado en la base de datos.";
            _tip.SetToolTip(pill, avisoMotivo);
        }

        ConectarClics(card, s.Id);
        return card;
    }

    private void Fila(Panel card, string titulo, string valor, int y)
    {
        card.Controls.Add(new Label
        {
            Text = titulo,
            Location = new Point(14, y),
            Size = new Size(112, 32),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = ColTexto,
        });

        var lblValor = new Label
        {
            Text = valor,
            Location = new Point(130, y),
            Size = new Size(210, 32),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.Black,
        };
        _tip.SetToolTip(lblValor, valor);
        card.Controls.Add(lblValor);
    }

    private void ConectarClics(Control c, int idSlot)
    {
        c.Click += (_, _) => Seleccionar(idSlot);
        c.DoubleClick += (_, _) => { Seleccionar(idSlot); CambiarManual(); };
        foreach (Control hijo in c.Controls) ConectarClics(hijo, idSlot);
    }

    private void Seleccionar(int idSlot)
    {
        _idSeleccionado = idSlot;
        foreach (Control c in _flowTarjetas.Controls)
            c.BackColor = c.Tag is int id && id == idSlot ? ColSeleccion : Color.White;
        _btnCambiar.Enabled = true;
    }

    // ---------- Cargar, poblar filtros y mostrar datos ----------
    private void CargarPeriodos()
    {
        try
        {
            _cargando = true;
            _cmbPeriodo.DataSource = _repo.Periodos();
            _cargando = false;
            Recargar();
        }
        catch (Exception ex) { Error("No se pudo conectar a la base de datos", ex); }
    }

    private void Recargar()
    {
        if (PeriodoActual is null) return;
        try
        {
            _slots = _repo.CargarSlots(PeriodoActual.Id);
            _maestros = _repo.CargarMaestros(PeriodoActual.Id);
            PoblarFiltros();
            MostrarSlots();
        }
        catch (Exception ex) { Error("No se pudieron cargar los datos", ex); }
    }

    private void PoblarFiltros()
    {
        var maestroPrevio = (_cmbFiltroMaestro.SelectedItem as FiltroMaestroItem)?.Id;
        var materiaPrevia = _cmbFiltroMateria.SelectedItem?.ToString();
        var paquetePrevio = _cmbFiltroPaquete.SelectedItem?.ToString();
        var horaPrevia = _cmbFiltroHora.SelectedItem?.ToString();
        var estadoPrevio = _cmbFiltroEstado.SelectedItem?.ToString();

        _cargando = true;
        try
        {
            var listaMaestros = new List<FiltroMaestroItem>
            {
                new(null, "Todos los maestros"),
                new(-1, "⏳ Sin asignar (Pendientes)")
            };
            listaMaestros.AddRange(_maestros
                .OrderBy(m => m.Clave)
                .Select(m => new FiltroMaestroItem(m.Id, $"{m.Clave} · {m.Nombre}")));
            _cmbFiltroMaestro.DataSource = listaMaestros;
            var idxMaestro = listaMaestros.FindIndex(x => x.Id == maestroPrevio);
            _cmbFiltroMaestro.SelectedIndex = idxMaestro >= 0 ? idxMaestro : 0;

            var materias = new List<string> { "Todas las materias" };
            materias.AddRange(_slots.Select(s => s.Materia).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x));
            _cmbFiltroMateria.DataSource = materias;
            _cmbFiltroMateria.SelectedIndex = materiaPrevia != null && materias.Contains(materiaPrevia) ? materias.IndexOf(materiaPrevia) : 0;

            var paquetes = new List<string> { "Todos" };
            paquetes.AddRange(_slots.Select(s => s.Paquete).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x));
            _cmbFiltroPaquete.DataSource = paquetes;
            _cmbFiltroPaquete.SelectedIndex = paquetePrevio != null && paquetes.Contains(paquetePrevio) ? paquetes.IndexOf(paquetePrevio) : 0;

            var horas = new List<string> { "Todas" };
            horas.AddRange(_slots.Select(s => s.Hora).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x));
            _cmbFiltroHora.DataSource = horas;
            _cmbFiltroHora.SelectedIndex = horaPrevia != null && horas.Contains(horaPrevia) ? horas.IndexOf(horaPrevia) : 0;

            var estados = new List<string> { "Todos", "Asignado", "Fijo", "Pendiente" };
            _cmbFiltroEstado.DataSource = estados;
            _cmbFiltroEstado.SelectedIndex = estadoPrevio != null && estados.Contains(estadoPrevio) ? estados.IndexOf(estadoPrevio) : 0;
        }
        finally
        {
            _cargando = false;
        }
    }

    private void ReiniciarFiltros()
    {
        _cargando = true;
        if (_cmbFiltroMaestro.Items.Count > 0) _cmbFiltroMaestro.SelectedIndex = 0;
        if (_cmbFiltroMateria.Items.Count > 0) _cmbFiltroMateria.SelectedIndex = 0;
        if (_cmbFiltroPaquete.Items.Count > 0) _cmbFiltroPaquete.SelectedIndex = 0;
        if (_cmbFiltroHora.Items.Count > 0) _cmbFiltroHora.SelectedIndex = 0;
        if (_cmbFiltroEstado.Items.Count > 0) _cmbFiltroEstado.SelectedIndex = 0;
        _cargando = false;
        MostrarSlots();
    }

    private List<Slot> ObtenerSlotsFiltrados()
    {
        IEnumerable<Slot> consulta = _slots;

        if (_cmbFiltroMaestro.SelectedItem is FiltroMaestroItem fm && fm.Id is int idMaestro)
        {
            consulta = idMaestro == -1
                ? consulta.Where(s => s.IdMaestro == null)
                : consulta.Where(s => s.IdMaestro == idMaestro);
        }

        if (_cmbFiltroMateria.SelectedIndex > 0 && _cmbFiltroMateria.SelectedItem is string mat)
            consulta = consulta.Where(s => s.Materia == mat);

        if (_cmbFiltroPaquete.SelectedIndex > 0 && _cmbFiltroPaquete.SelectedItem is string paq)
            consulta = consulta.Where(s => s.Paquete == paq);

        if (_cmbFiltroHora.SelectedIndex > 0 && _cmbFiltroHora.SelectedItem is string hora)
            consulta = consulta.Where(s => s.Hora == hora);

        if (_cmbFiltroEstado.SelectedIndex > 0 && _cmbFiltroEstado.SelectedItem is string est)
        {
            consulta = est switch
            {
                "Asignado" => consulta.Where(s => s.Estado == EstadoSlot.Asignado),
                "Fijo" => consulta.Where(s => s.Estado == EstadoSlot.Fijo),
                "Pendiente" => consulta.Where(s => s.Estado == EstadoSlot.Pendiente),
                _ => consulta
            };
        }

        return consulta
            .OrderBy(s => s.Paquete)
            .ThenBy(s => s.Hora)
            .ToList();
    }

    private void MostrarSlots()
    {
        var visibles = ObtenerSlotsFiltrados();

        _flowTarjetas.SuspendLayout();
        foreach (var c in _flowTarjetas.Controls.Cast<Control>().ToList()) c.Dispose();
        _flowTarjetas.Controls.Clear();
        foreach (var s in visibles) _flowTarjetas.Controls.Add(CrearTarjeta(s));
        _flowTarjetas.ResumeLayout();

        var pend = visibles.Count(s => s.Estado == EstadoSlot.Pendiente);
        _lblTotal.Text = visibles.Count == _slots.Count
            ? _slots.Count.ToString()
            : $"{visibles.Count} de {_slots.Count}";
        _lblAsignados.Text = (visibles.Count - pend).ToString();
        _lblPendientes.Text = pend.ToString();

        if (_idSeleccionado is int id && visibles.Any(s => s.Id == id)) Seleccionar(id);
        else { _idSeleccionado = null; _btnCambiar.Enabled = false; }
    }

    private string NombreMaestro(int? id) =>
        id is int i && _maestros.FirstOrDefault(m => m.Id == i) is { } m ? $"{m.Clave} · {m.Nombre}" : "—";

    // ---------- Asignación automática ----------
    private void Ejecutar(ModoAsignacion modo)
    {
        if (_slots.Count == 0) return;
        try
        {
            var resultado = Asignador.Asignar(_slots, _maestros, modo);
            ConfirmarYGuardar(resultado, modo == ModoAsignacion.Conservador ? "Asignacion" : "Reoptimizacion");
        }
        catch (Exception ex) { Error("No se pudo asignar", ex); }
    }

    // ---------- Cambio manual ----------
    private void CambiarManual()
    {
        if (_idSeleccionado is not int idElegido)
        {
            MessageBox.Show("Primero selecciona una tarjeta.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            var slot = _slots.First(s => s.Id == idElegido);
            var opciones = AjusteManual.Opciones(_slots, _maestros, slot.Id);

            var situacion = slot.IdMaestro is null
                ? "Sin maestro (pendiente)."
                : $"Maestro actual: {NombreMaestro(slot.IdMaestro)} ({slot.Estado}).";
            if (slot.Estado == EstadoSlot.Pendiente && !string.IsNullOrEmpty(slot.Motivo))
                situacion += Environment.NewLine + slot.Motivo;

            using var dlg = new FrmCambioManual(slot.Etiqueta, situacion, opciones, puedeQuitar: slot.IdMaestro != null);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var resultado = dlg.QuitarMaestro
                ? AjusteManual.Quitar(_slots, slot.Id)
                : AjusteManual.Aplicar(_slots, slot.Id, dlg.OpcionElegida!);

            ConfirmarYGuardar(resultado, "Manual");
        }
        catch (Exception ex) { Error("No se pudo hacer el cambio", ex); }
    }

    private bool ConfirmarYGuardar(ResultadoAsignacion resultado, string origen)
    {
        var errores = Asignador.Validar(resultado.Slots, _maestros);
        if (errores.Count > 0)
        {
            MessageBox.Show(string.Join(Environment.NewLine, errores),
                "El resultado no es válido. No se guardó nada.", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        if (resultado.Cambios.Count == 0)
        {
            MessageBox.Show("No hay nada que cambiar.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        var visibles = resultado.Cambios.Where(c => c.CambiaMaestro || c.EstadoAnterior != c.EstadoNuevo).ToList();
        if (visibles.Count > 0)
        {
            var filas = visibles.Select(c => new[]
            {
                _slots.First(s => s.Id == c.IdSlot).Etiqueta,
                NombreMaestro(c.MaestroAnterior),
                NombreMaestro(c.MaestroNuevo),
                c.EstadoNuevo.ToString(),
            }).ToList();

            var pendAntes = _slots.Count(s => s.Estado == EstadoSlot.Pendiente);
            var resumen = $"{visibles.Count} slots cambian. Pendientes: {pendAntes} → {resultado.Pendientes}.";
            using var dlg = new FrmVistaPrevia(resumen, filas);
            if (dlg.ShowDialog(this) != DialogResult.OK) return false;
        }

        _repo.GuardarCambios(resultado.Cambios, origen);
        Recargar();
        return true;
    }

    private void VerDisponibilidad()
    {
        try
        {
            var materias = _repo.CargarMaterias();
            var bloques = _repo.CargarBloques();
            using var frm = new FrmDisponibilidad(_maestros, _slots, materias, bloques);
            frm.ShowDialog(this);
        }
        catch (Exception ex) { Error("No se pudo mostrar la disponibilidad", ex); }
    }

    // ---------- Gestionar maestros (pantalla de Joss) ----------
    private void GestionarMaestros()
    {
        if (PeriodoActual is null) return;
        try
        {
            var materias = _repo.CargarMaterias();
            var bloques = _repo.CargarBloques();
            using var frm = new FrmGestionMaestros(_repo, PeriodoActual.Id, PeriodoActual.Clave, materias, bloques);
            frm.ShowDialog(this);
            if (frm.HuboCambios) Recargar();
        }
        catch (Exception ex) { Error("No se pudo abrir la gestión de maestros", ex); }
    }
    // ---------- Bitácora de cambios ----------
    private void VerBitacora()
    {
        if (PeriodoActual is null) return;
        try
        {
            using var frm = new FrmBitacora(new RepositorioBitacora(Configuracion.CadenaConexion), PeriodoActual.Id, PeriodoActual.Clave);
            frm.ShowDialog(this);
        }
        catch (Exception ex) { Error("No se pudo abrir la bitácora", ex); }
    }
    // ---------- Créditos ----------
    private void MostrarCreditos()
    {
        using var frm = new FrmCreditos();
        frm.ShowDialog(this);
        EvaluarCierreMenu();   // el menú se vuelve a cerrar si el mouse ya no está encima
    }

    // ---------- Carga por maestro ----------
    private void VerCarga()
    {
        if (PeriodoActual is null) return;
        using var frm = new FrmCarga(_maestros, _slots, PeriodoActual.Clave);
        frm.ShowDialog(this);
    }

    // ---------- Horario por maestro ----------
    private void VerHorarioMaestro()
    {
        if (PeriodoActual is null) return;
        try
        {
            var bloques = _repo.CargarBloques();
            using var frm = new FrmHorarioMaestro(
                new RepositorioHorario(Configuracion.CadenaConexion), _maestros, bloques,
                PeriodoActual.Id, PeriodoActual.Clave);
            frm.ShowDialog(this);
        }
        catch (Exception ex) { Error("No se pudo abrir el horario", ex); }
    }

    private void Limpiar()
    {
        if (PeriodoActual is null) return;

        var conMaestro = _slots.Count(s => s.IdMaestro != null);
        var celdas = _maestros.Sum(m => m.Ofrece.Count);
        if (conMaestro == 0 && celdas == 0)
        {
            MessageBox.Show("No hay nada que limpiar.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var fijos = _slots.Count(s => s.Estado == EstadoSlot.Fijo);
        var nl = Environment.NewLine;
        var resumen = $"Periodo {PeriodoActual.Clave}:{nl}"
                    + $"• Se quitará el maestro de {conMaestro} slots" + (fijos > 0 ? $" ({fijos} fijos, hechos a mano)" : "") + $".{nl}"
                    + "• La materia y la hora de cada grupo se conservan; los slots quedan pendientes.";

        using var dlg = new FrmLimpiar(resumen, celdas);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        if (dlg.IncluirDisponibilidad)
        {
            var seguro = MessageBox.Show(
                "Se borrará la disponibilidad de TODOS los maestros en este periodo y tendrás que capturarla de nuevo. ¿Seguro?",
                "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (seguro != DialogResult.Yes) return;
        }

        try
        {
            _repo.LimpiarPeriodo(PeriodoActual.Id, dlg.IncluirDisponibilidad);
            Recargar();
        }
        catch (Exception ex) { Error("No se pudo limpiar", ex); }
    }

    private void Error(string titulo, Exception ex) =>
        MessageBox.Show(ex.Message, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);

    // Clase auxiliar para pintar el color personalizado al pasar el mouse o seleccionar el menú
    private sealed class MenuColorRenderer : ToolStripProfessionalRenderer
    {
        private readonly Color _colorSeleccion;
        public MenuColorRenderer(Color colorSeleccion) : base(new MenuColorTable(colorSeleccion))
        {
            _colorSeleccion = colorSeleccion;
        }
    }

    private sealed class MenuColorTable : ProfessionalColorTable
    {
        private readonly Color _colorSeleccion;
        public MenuColorTable(Color colorSeleccion) { _colorSeleccion = colorSeleccion; }
        public override Color MenuItemSelected => _colorSeleccion;
        public override Color MenuItemSelectedGradientBegin => _colorSeleccion;
        public override Color MenuItemSelectedGradientEnd => _colorSeleccion;
        public override Color MenuItemBorder => _colorSeleccion;
        public override Color CheckBackground => _colorSeleccion;
        public override Color ImageMarginGradientBegin => Color.White;
        public override Color ImageMarginGradientMiddle => Color.White;
        public override Color ImageMarginGradientEnd => Color.White;
    }
}