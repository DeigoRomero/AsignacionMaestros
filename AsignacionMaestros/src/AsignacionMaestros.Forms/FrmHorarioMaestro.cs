using AsignacionMaestros.Core;
using AsignacionMaestros.Forms.Datos;
using Microsoft.Data.SqlClient;

namespace AsignacionMaestros.Forms;

/// <summary>Una clase del horario de un maestro (viene de la vista vw_HorarioMaestro).</summary>
public sealed record HorarioFila(int Bloque, string Paquete, string Materia, string Estado);

/// <summary>Solo lectura de la vista vw_HorarioMaestro. Corre antes 6_VistaHorarioMaestro.sql.</summary>
public sealed class RepositorioHorario
{
    private readonly string _cadena;
    public RepositorioHorario(string cadena) => _cadena = cadena;

    public List<HorarioFila> Consultar(int idPeriodo, int idMaestro)
    {
        const string sql = @"
SELECT IdBloque, Paquete, Materia, Estado
FROM   vw_HorarioMaestro
WHERE  IdPeriodo = @per AND IdMaestro = @m
ORDER  BY IdBloque";

        using var cn = new SqlConnection(_cadena);
        cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@per", idPeriodo);
        cmd.Parameters.AddWithValue("@m", idMaestro);
        using var rd = cmd.ExecuteReader();
        var lista = new List<HorarioFila>();
        while (rd.Read())
            lista.Add(new HorarioFila(rd.GetByte(0), rd.GetString(1), rd.GetString(2), rd.GetString(3)));   // TINYINT -> byte
        return lista;
    }
}

/// <summary>
/// Horario de un maestro: una fila por hora del día. Las clases salen de la vista vw_HorarioMaestro;
/// las horas sin clase se marcan como "Libre" (si el maestro las ofrece) o "—" (si no puede a esa hora).
/// </summary>
public sealed class FrmHorarioMaestro : Form
{
    private static readonly Color ColFondo = Color.FromArgb(227, 237, 247);
    private static readonly Color ColTexto = Color.FromArgb(35, 55, 80);

    private sealed record MaestroItem(Maestro Maestro)
    {
        public override string ToString() => $"{Maestro.Clave} · {Maestro.Nombre}";
    }

    private readonly RepositorioHorario _repo;
    private readonly IReadOnlyList<BloqueItem> _bloques;
    private readonly int _idPeriodo;

    private readonly ComboBox _cmbMaestro = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 440 };
    private readonly Label _lblResumen = new()
    {
        Dock = DockStyle.Top, Height = 34, Padding = new Padding(8, 8, 8, 0), ForeColor = ColTexto,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
    };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
    };

    public FrmHorarioMaestro(
        RepositorioHorario repo, IReadOnlyList<Maestro> maestros, IReadOnlyList<BloqueItem> bloques,
        int idPeriodo, string clavePeriodo)
    {
        _repo = repo;
        _bloques = bloques;
        _idPeriodo = idPeriodo;

        Text = $"Horario por maestro — Periodo {clavePeriodo}";
        Size = new Size(760, 480);
        MinimumSize = new Size(600, 360);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = ColFondo;

        _grid.Columns.Add("Hora", "Hora");
        _grid.Columns.Add("Grupo", "Grupo");
        _grid.Columns.Add("Materia", "Materia");
        _grid.Columns.Add("Estado", "Estado");
        _grid.Columns["Hora"]!.FillWeight = 20;
        _grid.Columns["Grupo"]!.FillWeight = 18;
        _grid.Columns["Materia"]!.FillWeight = 62;
        _grid.Columns["Estado"]!.FillWeight = 28;

        var panelSuperior = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        panelSuperior.Controls.Add(new Label
        {
            Text = "Maestro:", AutoSize = true, Margin = new Padding(0, 6, 4, 0), ForeColor = ColTexto,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        });
        panelSuperior.Controls.Add(_cmbMaestro);

        // Orden de agregado: el Fill primero y los demás después (así WinForms acomoda bien los bordes).
        Controls.Add(_grid);
        Controls.Add(_lblResumen);
        Controls.Add(panelSuperior);

        foreach (var m in maestros.OrderBy(m => m.Clave, StringComparer.Ordinal))
            _cmbMaestro.Items.Add(new MaestroItem(m));

        _cmbMaestro.SelectedIndexChanged += (_, _) => Mostrar();
        Load += (_, _) => { if (_cmbMaestro.Items.Count > 0) _cmbMaestro.SelectedIndex = 0; };
    }

    private void Mostrar()
    {
        if (_cmbMaestro.SelectedItem is not MaestroItem item) return;
        var m = item.Maestro;

        try
        {
            var clases = _repo.Consultar(_idPeriodo, m.Id).ToDictionary(f => f.Bloque);
            var horasQueOfrece = m.Ofrece.Select(o => o.Bloque).ToHashSet();

            _grid.Rows.Clear();
            foreach (var b in _bloques)
            {
                if (clases.TryGetValue(b.Id, out var f))
                {
                    var i = _grid.Rows.Add(b.Etiqueta, f.Paquete, f.Materia, f.Estado);
                    Pintar(_grid.Rows[i], Color.LightSkyBlue, Color.Black);
                }
                else if (horasQueOfrece.Contains(b.Id))
                {
                    var i = _grid.Rows.Add(b.Etiqueta, "", "", "Libre (disponible)");
                    Pintar(_grid.Rows[i], Color.Honeydew, Color.Black);
                }
                else
                {
                    var i = _grid.Rows.Add(b.Etiqueta, "", "", "—");
                    Pintar(_grid.Rows[i], Color.White, Color.Gray);
                }
            }
            _grid.ClearSelection();

            _lblResumen.Text = clases.Count == 0
                ? $"{m.Clave} no tiene clases asignadas. Ofrece {horasQueOfrece.Count} horas distintas."
                : $"{m.Clave} tiene {clases.Count} clases asignadas. Ofrece {horasQueOfrece.Count} horas distintas.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message + Environment.NewLine + Environment.NewLine +
                            "¿Ya corriste 6_VistaHorarioMaestro.sql en tu base de datos?",
                "No se pudo cargar el horario", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // La fila no cambia de color al hacer clic: es una vista, no un editor.
    private static void Pintar(DataGridViewRow fila, Color fondo, Color letra)
    {
        fila.DefaultCellStyle.BackColor = fondo;
        fila.DefaultCellStyle.SelectionBackColor = fondo;
        fila.DefaultCellStyle.ForeColor = letra;
        fila.DefaultCellStyle.SelectionForeColor = letra;
    }
}
