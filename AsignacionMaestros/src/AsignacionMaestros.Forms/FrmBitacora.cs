using AsignacionMaestros.Forms.Datos;

namespace AsignacionMaestros.Forms;

/// <summary>
/// Visor de solo lectura de la bitácora de asignaciones del periodo: quién cambió qué slot, cuándo y por qué origen
/// (Manual, Asignacion, Reoptimizacion, Limpieza, CambioDisponibilidad, BajaMaestro, EliminacionDirecta...).
/// </summary>
public sealed class FrmBitacora : Form
{
    private readonly RepositorioBitacora _repo;
    private readonly int _idPeriodo;

    private static readonly Color ColFondo = Color.FromArgb(227, 237, 247);
    private static readonly Color ColTexto = Color.FromArgb(35, 55, 80);

    private readonly ComboBox _cmbOrigen = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Width = 190,
    };
    private readonly TextBox _txtBuscar = new() { Width = 220, PlaceholderText = "Maestro, grupo o materia…" };
    private readonly DateTimePicker _dtpDesde = new()
    {
        Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Width = 115,
    };
    private readonly DateTimePicker _dtpHasta = new()
    {
        Format = DateTimePickerFormat.Short, ShowCheckBox = true, Checked = false, Width = 115,
    };
    private readonly Button _btnLimpiar = new() { Text = "Limpiar filtros", AutoSize = true };
    private readonly Label _lblResumen = new()
    {
        Dock = DockStyle.Bottom, Height = 30, Padding = new Padding(8, 6, 8, 0), ForeColor = ColTexto,
    };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
    };

    // Espera un momento después de teclear para no consultar la BD con cada letra.
    private readonly System.Windows.Forms.Timer _espera = new() { Interval = 400 };
    private bool _cargando;

    public FrmBitacora(RepositorioBitacora repo, int idPeriodo, string clavePeriodo)
    {
        _repo = repo;
        _idPeriodo = idPeriodo;

        Text = $"Bitácora de cambios — Periodo {clavePeriodo}";
        Size = new Size(1180, 640);
        MinimumSize = new Size(900, 420);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = ColFondo;

        _grid.Columns.Add("Fecha", "Fecha y hora");
        _grid.Columns.Add("Origen", "Origen");
        _grid.Columns.Add("Slot", "Slot");
        _grid.Columns.Add("Antes", "Maestro antes");
        _grid.Columns.Add("Despues", "Maestro después");
        _grid.Columns.Add("Estado", "Estado");
        _grid.Columns.Add("Usuario", "Usuario");
        _grid.Columns["Fecha"]!.FillWeight = 24;
        _grid.Columns["Fecha"]!.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm:ss";
        _grid.Columns["Origen"]!.FillWeight = 24;
        _grid.Columns["Slot"]!.FillWeight = 42;
        _grid.Columns["Antes"]!.FillWeight = 34;
        _grid.Columns["Despues"]!.FillWeight = 34;
        _grid.Columns["Estado"]!.FillWeight = 26;
        _grid.Columns["Usuario"]!.FillWeight = 22;

        var panelSuperior = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        panelSuperior.Controls.Add(Etiqueta("Origen:"));
        panelSuperior.Controls.Add(_cmbOrigen);
        panelSuperior.Controls.Add(Etiqueta("Buscar:"));
        panelSuperior.Controls.Add(_txtBuscar);
        panelSuperior.Controls.Add(Etiqueta("Desde:"));
        panelSuperior.Controls.Add(_dtpDesde);
        panelSuperior.Controls.Add(Etiqueta("Hasta:"));
        panelSuperior.Controls.Add(_dtpHasta);
        panelSuperior.Controls.Add(_btnLimpiar);

        // Orden de agregado: el Fill primero y los demás después (así WinForms acomoda bien los bordes).
        Controls.Add(_grid);
        Controls.Add(_lblResumen);
        Controls.Add(panelSuperior);

        _cmbOrigen.SelectedIndexChanged += (_, _) => { if (!_cargando) Cargar(); };
        _dtpDesde.ValueChanged += (_, _) => { if (!_cargando) Cargar(); };
        _dtpHasta.ValueChanged += (_, _) => { if (!_cargando) Cargar(); };
        _txtBuscar.TextChanged += (_, _) => { if (_cargando) return; _espera.Stop(); _espera.Start(); };
        _espera.Tick += (_, _) => { _espera.Stop(); Cargar(); };
        _btnLimpiar.Click += (_, _) => LimpiarFiltros();
        FormClosed += (_, _) => _espera.Dispose();

        Load += (_, _) => Iniciar();
    }

    private static Label Etiqueta(string texto) => new()
    {
        Text = texto, AutoSize = true, Margin = new Padding(8, 6, 4, 0), ForeColor = ColTexto,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
    };

    private void Iniciar()
    {
        try
        {
            _cargando = true;
            _cmbOrigen.Items.Add("Todos");
            foreach (var o in _repo.Origenes()) _cmbOrigen.Items.Add(o);
            _cmbOrigen.SelectedIndex = 0;
            _cargando = false;
            Cargar();
        }
        catch (Exception ex)
        {
            _cargando = false;
            MessageBox.Show(ex.Message, "No se pudo abrir la bitácora", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LimpiarFiltros()
    {
        _cargando = true;
        _cmbOrigen.SelectedIndex = 0;
        _txtBuscar.Clear();
        _dtpDesde.Checked = false;
        _dtpHasta.Checked = false;
        _cargando = false;
        Cargar();
    }

    private void Cargar()
    {
        try
        {
            var origen = _cmbOrigen.SelectedIndex > 0 ? _cmbOrigen.SelectedItem as string : null;
            DateTime? desde = _dtpDesde.Checked ? _dtpDesde.Value.Date : null;
            DateTime? hasta = _dtpHasta.Checked ? _dtpHasta.Value.Date.AddDays(1) : null;   // incluye todo el día "hasta"

            var (filas, total) = _repo.Consultar(_idPeriodo, origen, _txtBuscar.Text, desde, hasta);

            _grid.SuspendLayout();
            _grid.Rows.Clear();
            foreach (var f in filas)
            {
                var estado = f.EstadoAntes == f.EstadoDespues ? f.EstadoDespues : $"{f.EstadoAntes} → {f.EstadoDespues}";
                _grid.Rows.Add(f.Fecha, f.Origen, f.Slot, f.MaestroAntes ?? "—", f.MaestroDespues ?? "—", estado, f.Usuario);
            }
            _grid.ClearSelection();
            _grid.ResumeLayout();

            _lblResumen.Text = total == 0
                ? "No hay movimientos con esos filtros."
                : total > filas.Count
                    ? $"Mostrando los {filas.Count} más recientes de {total} movimientos. Usa los filtros para acotar."
                    : $"{total} movimientos.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "No se pudo consultar la bitácora", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
