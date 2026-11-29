using System.Globalization;
using AsignacionMaestros.Forms.Datos;
namespace AsignacionMaestros.Forms;

public sealed class FrmGestionMaestros : Form
{
    private readonly Repositorio _repo;
    private readonly int _idPeriodo;
    private readonly string _clavePeriodo;
    private readonly List<MateriaItem> _materias;
    private readonly List<BloqueItem> _bloques;

    // Colores idénticos a FrmPrincipal
    private static readonly Color ColFondo = Color.FromArgb(227, 237, 247);
    private static readonly Color ColPanel = Color.FromArgb(214, 228, 242);
    private static readonly Color ColTexto = Color.FromArgb(35, 55, 80);

    // Controles lado izquierdo (Listado / Búsqueda)
    private readonly TextBox _txtBuscar = new() { Width = 190, Font = new Font("Segoe UI", 9.5f) };
    private readonly ComboBox _cmbEstadoFiltro = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 115,
        Font = new Font("Segoe UI", 9.5f)
    };
    private readonly DataGridView _dgvMaestros = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 9.5f)
    };

    // Controles lado derecho (Formulario Alta / Edición)
    private readonly Label _lblModo = new()
    {
        Text = "Nuevo maestro",
        AutoSize = true,
        Font = new Font("Segoe UI", 12f, FontStyle.Bold),
        ForeColor = ColTexto
    };
    private readonly TextBox _txtClave = new() { Width = 110, MaxLength = 10, Font = new Font("Segoe UI", 10f) };
    private readonly TextBox _txtNombre = new() { Width = 310, MaxLength = 100, Font = new Font("Segoe UI", 10f) };
    private readonly CheckBox _chkActivo = new()
    {
        Text = "Maestro activo",
        Checked = true,
        AutoSize = true,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        ForeColor = ColTexto
    };
    private readonly TextBox _txtFiltrarMateria = new() { Width = 230, Font = new Font("Segoe UI", 9f) };

    // Matriz de checkboxes: filas = Materias, columnas = Bloques horarios
    private readonly DataGridView _dgvMatriz = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 9f)
    };

    // Ignora mayúsculas y acentos: "jose" encuentra "José".
    private static bool Contiene(string texto, string filtro) =>
        CultureInfo.CurrentCulture.CompareInfo.IndexOf(
            texto, filtro, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    // Botones
    private readonly Button _btnNuevo = Boton("➕ Nuevo", Color.FromArgb(91, 127, 163));
    private readonly Button _btnGuardar = Boton("💾 Guardar cambios", Color.FromArgb(91, 181, 154));
    private readonly Button _btnBajaReactivar = Boton("🚫 Dar de baja", Color.FromArgb(229, 83, 75));
    private readonly Button _btnMarcarFila = BotonMini("Marcar toda la materia");
    private readonly Button _btnDesmarcarTodo = BotonMini("Limpiar horas");
    private readonly Button _btnEliminarDefinitivo = Boton("🗑️ Eliminar", Color.FromArgb(140, 45, 45));

    private List<Repositorio.MaestroCrudDto> _todos = new();
    private int? _idEditando;
    private readonly HashSet<(int IdMateria, int Bloque)> _seleccionActual = new();
    private bool _cargandoUI;

    public bool HuboCambios { get; private set; }

    public FrmGestionMaestros(
        Repositorio repo,
        int idPeriodo,
        string clavePeriodo,
        List<MateriaItem> materias,
        List<BloqueItem> bloques)
    {
        _repo = repo;
        _idPeriodo = idPeriodo;
        _clavePeriodo = clavePeriodo;
        _materias = materias;
        _bloques = bloques;

        Text = $"Gestión de Maestros y Disponibilidad — Periodo {_clavePeriodo}";
        Size = new Size(1220, 720);
        MinimumSize = new Size(1020, 600);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = ColFondo;
        Font = new Font("Segoe UI", 9.5f);

        ConstruirInterfaz();
        ConfigurarGridMaestros();
        ConfigurarGridMatriz();
        ConectarEventos();

        CargarListaMaestros();
        PrepararNuevoMaestro();
    }

    private void ConstruirInterfaz()
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 430,
            FixedPanel = FixedPanel.Panel1,
            BackColor = ColFondo,
            Padding = new Padding(10)
        };

        // ----- PANEL IZQUIERDO: BUSCADOR + LISTA DE MAESTROS -----
        var izq = new Panel { Dock = DockStyle.Fill, BackColor = ColPanel, Padding = new Padding(10) };

        var barraBusqueda = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            WrapContents = false
        };
        barraBusqueda.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Margin = new Padding(0, 6, 4, 0), ForeColor = ColTexto, Font = new Font("Segoe UI", 9f, FontStyle.Bold) });
        barraBusqueda.Controls.Add(_txtBuscar);
        _cmbEstadoFiltro.Items.AddRange(new object[] { "Todos", "Activos", "Inactivos" });
        _cmbEstadoFiltro.SelectedIndex = 0;
        barraBusqueda.Controls.Add(_cmbEstadoFiltro);

        var pieIzq = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Padding = new Padding(0, 6, 0, 0),
            WrapContents = false
        };
        pieIzq.Controls.Add(_btnNuevo);
        pieIzq.Controls.Add(_btnBajaReactivar);
        pieIzq.Controls.Add(_btnEliminarDefinitivo);

        izq.Controls.Add(_dgvMaestros);
        izq.Controls.Add(pieIzq);
        izq.Controls.Add(barraBusqueda);
        split.Panel1.Controls.Add(izq);

        // ----- PANEL DERECHO: DATOS DEL MAESTRO + MATRIZ HORARIOS -----
        var der = new Panel { Dock = DockStyle.Fill, BackColor = ColPanel, Padding = new Padding(12) };

        var cabeceraDer = new Panel { Dock = DockStyle.Top, Height = 115 };
        _lblModo.Location = new Point(4, 2);
        cabeceraDer.Controls.Add(_lblModo);

        var lblC = new Label { Text = "Clave:", Location = new Point(4, 38), AutoSize = true, ForeColor = ColTexto, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        _txtClave.Location = new Point(55, 35);

        var lblN = new Label { Text = "Nombre:", Location = new Point(180, 38), AutoSize = true, ForeColor = ColTexto, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        _txtNombre.Location = new Point(245, 35);

        _chkActivo.Location = new Point(575, 37);

        var lblFM = new Label { Text = "Filtrar materia:", Location = new Point(4, 80), AutoSize = true, ForeColor = ColTexto, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _txtFiltrarMateria.Location = new Point(105, 76);
        _btnMarcarFila.Location = new Point(350, 75);
        _btnDesmarcarTodo.Location = new Point(515, 75);

        cabeceraDer.Controls.AddRange(new Control[] { lblC, _txtClave, lblN, _txtNombre, _chkActivo, lblFM, _txtFiltrarMateria, _btnMarcarFila, _btnDesmarcarTodo });

        var pieDer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 0, 0)
        };
        pieDer.Controls.Add(_btnGuardar);

        der.Controls.Add(_dgvMatriz);
        der.Controls.Add(pieDer);
        der.Controls.Add(cabeceraDer);
        split.Panel2.Controls.Add(der);

        Controls.Add(split);
    }

    private void ConfigurarGridMaestros()
    {
        _dgvMaestros.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", Visible = false });
        _dgvMaestros.Columns.Add(new DataGridViewTextBoxColumn { Name = "Clave", HeaderText = "Clave", FillWeight = 22 });
        _dgvMaestros.Columns.Add(new DataGridViewTextBoxColumn { Name = "Nombre", HeaderText = "Nombre", FillWeight = 58 });
        _dgvMaestros.Columns.Add(new DataGridViewTextBoxColumn { Name = "Estado", HeaderText = "Estado", FillWeight = 20 });
    }

    private void ConfigurarGridMatriz()
    {
        _dgvMatriz.Columns.Add(new DataGridViewTextBoxColumn { Name = "IdMateria", Visible = false });
        _dgvMatriz.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Materia",
            HeaderText = "Materia",
            ReadOnly = true,
            Width = 310
        });

        foreach (var b in _bloques)
        {
            _dgvMatriz.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = $"B_{b.Id}",
                HeaderText = b.Etiqueta,
                Tag = b.Id,
                Width = 68
            });
        }
    }

    private void ConectarEventos()
    {
        _txtBuscar.TextChanged += (_, _) => FiltrarTablaMaestros();
        _cmbEstadoFiltro.SelectedIndexChanged += (_, _) => FiltrarTablaMaestros();
        _dgvMaestros.SelectionChanged += (_, _) => AlSeleccionarMaestro();

        _txtFiltrarMateria.TextChanged += (_, _) => PoblarMatriz();
        _dgvMatriz.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_dgvMatriz.IsCurrentCellDirty)
                _dgvMatriz.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _dgvMatriz.CellValueChanged += (_, e) =>
        {
            if (_cargandoUI || e.RowIndex < 0 || e.ColumnIndex < 2) return;
            int idMat = (int)_dgvMatriz.Rows[e.RowIndex].Cells["IdMateria"].Value;
            int bloque = (int)_dgvMatriz.Columns[e.ColumnIndex].Tag!;
            bool marcado = Convert.ToBoolean(_dgvMatriz.Rows[e.RowIndex].Cells[e.ColumnIndex].Value);

            if (marcado) _seleccionActual.Add((idMat, bloque));
            else _seleccionActual.Remove((idMat, bloque));
        };

        _btnNuevo.Click += (_, _) => PrepararNuevoMaestro();
        _btnGuardar.Click += (_, _) => Guardar();
        _btnBajaReactivar.Click += (_, _) => AlternarBaja();
      
        _btnEliminarDefinitivo.Click += (_, _) =>
        {
            if (_idEditando is not int id) return;
            var m = _todos.FirstOrDefault(x => x.Id == id);
            if (m is null) return;

            var resp = MessageBox.Show(
    $"¿Eliminar DEFINITIVAMENTE a {m.Clave} · {m.Nombre}?\n\n" +
    "Sus slots quedarán pendientes y se borrará su disponibilidad. " +
    "En la bitácora se conservan los movimientos, pero sin su nombre.\n\n" +
    "Si solo dejó de dar clase, mejor usa «Dar de baja».\n\n" +
    "Esta acción no se puede deshacer.",
    "Eliminación permanente",
    MessageBoxButtons.YesNo,
    MessageBoxIcon.Warning,
    MessageBoxDefaultButton.Button2);

            if (resp != DialogResult.Yes) return;

            try
            {
                _repo.EliminarMaestroDefinitivo(id);
                HuboCambios = true;
                CargarListaMaestros();
                PrepararNuevoMaestro();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "No se pudo eliminar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        _btnMarcarFila.Click += (_, _) =>
        {
            if (_dgvMatriz.CurrentRow is null) return;
            int idMat = (int)_dgvMatriz.CurrentRow.Cells["IdMateria"].Value;
            foreach (var b in _bloques) _seleccionActual.Add((idMat, b.Id));
            PoblarMatriz();
        };

        _btnDesmarcarTodo.Click += (_, _) =>
        {
            _seleccionActual.Clear();
            PoblarMatriz();
        };
    }

    private void CargarListaMaestros()
    {
        _todos = _repo.CargarTodosLosMaestros(_idPeriodo);
        FiltrarTablaMaestros();
    }

    private void FiltrarTablaMaestros()
    {
        string q = _txtBuscar.Text.Trim();
        int filtroEst = _cmbEstadoFiltro.SelectedIndex; // 0=Todos, 1=Activos, 2=Inactivos

        var filtrados = _todos.Where(m =>
    (filtroEst == 0 || (filtroEst == 1 && m.Activo) || (filtroEst == 2 && !m.Activo)) &&
    (string.IsNullOrEmpty(q) || Contiene(m.Clave, q) || Contiene(m.Nombre, q))
).ToList();

        _cargandoUI = true;
        _dgvMaestros.Rows.Clear();
        foreach (var m in filtrados)
        {
            int idx = _dgvMaestros.Rows.Add(m.Id, m.Clave, m.Nombre, m.Activo ? "Activo" : "Inactivo");
            if (!m.Activo)
                _dgvMaestros.Rows[idx].DefaultCellStyle.ForeColor = Color.Gray;
        }
        _cargandoUI = false;

        if (_idEditando is int idSel)
        {
            foreach (DataGridViewRow row in _dgvMaestros.Rows)
            {
                if ((int)row.Cells["Id"].Value == idSel)
                {
                    row.Selected = true;
                    break;
                }
            }
        }
    }

    private void AlSeleccionarMaestro()
    {
        if (_cargandoUI || _dgvMaestros.SelectedRows.Count == 0) return;

        int id = (int)_dgvMaestros.SelectedRows[0].Cells["Id"].Value;
        var m = _todos.FirstOrDefault(x => x.Id == id);
        if (m is null) return;

        _idEditando = m.Id;
        _lblModo.Text = $"Editando: {m.Clave}";
        _txtClave.Text = m.Clave;
        _txtNombre.Text = m.Nombre;
        _chkActivo.Checked = m.Activo;

        _seleccionActual.Clear();
        foreach (var celda in m.Ofrece) _seleccionActual.Add(celda);

        _btnBajaReactivar.Enabled = true;
        _btnEliminarDefinitivo.Enabled = true;
        _btnBajaReactivar.Text = m.Activo ? "🚫 Dar de baja" : "✅ Reactivar";
        _btnBajaReactivar.BackColor = m.Activo ? Color.FromArgb(229, 83, 75) : Color.FromArgb(91, 181, 154);

        PoblarMatriz();
    }

    private void PrepararNuevoMaestro()
    {
        _dgvMaestros.ClearSelection();
        _idEditando = null;
        _lblModo.Text = "Nuevo maestro";
        _txtClave.Text = _repo.SugerirSiguienteClaveMaestro();
        _txtNombre.Clear();
        _chkActivo.Checked = true;
        _seleccionActual.Clear();
        _btnBajaReactivar.Enabled = false;
        _btnEliminarDefinitivo.Enabled = false;
        PoblarMatriz();
        _txtNombre.Focus();
    }

    private void PoblarMatriz()
    {
        string filtroMat = _txtFiltrarMateria.Text.Trim();
        var mats = string.IsNullOrEmpty(filtroMat)
    ? _materias
    : _materias.Where(x => Contiene(x.Clave, filtroMat) || Contiene(x.Nombre, filtroMat)).ToList();

        _cargandoUI = true;
        _dgvMatriz.Rows.Clear();
        foreach (var mat in mats)
        {
            var valores = new object[2 + _bloques.Count];
            valores[0] = mat.Id;
            valores[1] = $"{mat.Clave} · {mat.Nombre}";
            for (int i = 0; i < _bloques.Count; i++)
                valores[2 + i] = _seleccionActual.Contains((mat.Id, _bloques[i].Id));

            _dgvMatriz.Rows.Add(valores);
        }
        _cargandoUI = false;
    }

    private void Guardar()
    {
        string clave = _txtClave.Text.Trim();
        string nombre = _txtNombre.Text.Trim();

        if (string.IsNullOrWhiteSpace(clave) || string.IsNullOrWhiteSpace(nombre))
        {
            MessageBox.Show("Escribe la clave y el nombre del maestro.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_todos.Any(m => m.Clave.Equals(clave, StringComparison.OrdinalIgnoreCase) && m.Id != _idEditando))
        {
            MessageBox.Show($"Ya existe otro maestro con la clave '{clave}'.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _repo.GuardarMaestroCompleto(_idPeriodo, _idEditando, clave, nombre, _chkActivo.Checked, _seleccionActual);
            HuboCambios = true;
            MessageBox.Show("Maestro y disponibilidad guardados correctamente.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            CargarListaMaestros();
            if (_idEditando is null) PrepararNuevoMaestro();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error al guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AlternarBaja()
    {
        if (_idEditando is not int id) return;
        var m = _todos.FirstOrDefault(x => x.Id == id);
        if (m is null) return;

        bool nuevoActivo = !m.Activo;
        string msg = nuevoActivo
            ? $"¿Reactivar a {m.Clave} · {m.Nombre}?"
            : $"¿Dar de baja a {m.Clave} · {m.Nombre}?\n\nSi tiene clases asignadas en {_clavePeriodo}, quedarán pendientes.";

        if (MessageBox.Show(msg, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            _repo.CambiarEstadoActivoMaestro(_idPeriodo, id, nuevoActivo);
            HuboCambios = true;
            CargarListaMaestros();
            AlSeleccionarMaestro();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error al cambiar estado", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Button Boton(string texto, Color color)
    {
        var b = new Button
        {
            Text = texto,
            AutoSize = true,
            MinimumSize = new Size(135, 34),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Button BotonMini(string texto)
    {
        var b = new Button
        {
            Text = texto,
            AutoSize = true,
            Height = 26,
            BackColor = Color.White,
            ForeColor = ColTexto,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(180, 195, 210);
        return b;
    }


}