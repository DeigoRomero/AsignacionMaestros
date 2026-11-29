using System.ComponentModel;
using System.Text;
using AsignacionMaestros.Core;

namespace AsignacionMaestros.Forms;

/// <summary>
/// Reporte de solo lectura: cuántos slots (horas) tiene asignados cada maestro frente a lo que ofrece.
/// Se calcula en memoria con lo que ya cargó FrmPrincipal; no consulta la base de datos.
/// Se puede ordenar con clic en los encabezados y exportar a CSV (abre bien en Excel).
/// </summary>
public sealed class FrmCarga : Form
{
    private static readonly Color ColFondo = Color.FromArgb(227, 237, 247);
    private static readonly Color ColTexto = Color.FromArgb(35, 55, 80);
    private static readonly Color ColLleno = Color.FromArgb(255, 236, 179);   // ocupado todas las horas

    private readonly string _clavePeriodo;
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
    };
    private readonly Label _lblResumen = new()
    {
        Dock = DockStyle.Top, Height = 34, Padding = new Padding(8, 8, 8, 0), ForeColor = ColTexto,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
    };
    private readonly Label _lblLeyenda = new()
    {
        Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(8, 6, 8, 0), ForeColor = ColTexto,
        Text = "Amarillo = ocupado en todas las horas del día   ·   gris = sin asignaciones   ·   clic en un encabezado para ordenar",
    };
    private readonly Button _btnExportar = new() { Text = "Exportar CSV", AutoSize = true };
    private readonly Button _btnCerrar = new() { Text = "Cerrar", AutoSize = true, DialogResult = DialogResult.Cancel };

    public FrmCarga(IReadOnlyList<Maestro> maestros, IReadOnlyList<Slot> slots, string clavePeriodo)
    {
        _clavePeriodo = clavePeriodo;
        Text = $"Carga por maestro — Periodo {clavePeriodo}";
        Size = new Size(960, 620);
        MinimumSize = new Size(760, 400);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = ColFondo;

        _grid.Columns.Add("Clave", "Clave");
        _grid.Columns.Add("Nombre", "Nombre");
        _grid.Columns.Add("Asignados", "Slots asignados");
        _grid.Columns.Add("Fijos", "De ellos, fijos");
        _grid.Columns.Add("Horas", "Horas distintas que ofrece");
        _grid.Columns.Add("Materias", "Materias que ofrece");
        _grid.Columns.Add("Uso", "Uso");
        _grid.Columns["Clave"]!.FillWeight = 14;
        _grid.Columns["Nombre"]!.FillWeight = 44;
        foreach (var c in new[] { "Asignados", "Fijos", "Horas", "Materias", "Uso" })
        {
            _grid.Columns[c]!.FillWeight = 20;
            _grid.Columns[c]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
        _grid.Columns["Uso"]!.DefaultCellStyle.Format = "0'%'";

        var botones = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(6), FlowDirection = FlowDirection.RightToLeft,
        };
        botones.Controls.Add(_btnCerrar);       // con RightToLeft, el primero queda a la derecha
        botones.Controls.Add(_btnExportar);

        // Orden de agregado: el Fill primero y los demás después (así WinForms acomoda bien los bordes).
        Controls.Add(_grid);
        Controls.Add(_lblLeyenda);
        Controls.Add(botones);
        Controls.Add(_lblResumen);
        CancelButton = _btnCerrar;

        _btnExportar.Click += (_, _) => Exportar();
        Calcular(maestros, slots);
    }

    private void Calcular(IReadOnlyList<Maestro> maestros, IReadOnlyList<Slot> slots)
    {
        var totalHoras = slots.Select(s => s.Bloque).Distinct().Count();   // horas que tiene el día
        int sinClase = 0, llenos = 0, suma = 0, maximo = 0;

        foreach (var m in maestros.OrderBy(m => m.Clave, StringComparer.Ordinal))
        {
            var suyos = slots.Where(s => s.IdMaestro == m.Id).ToList();
            var asignados = suyos.Count;
            var fijos = suyos.Count(s => s.Estado == EstadoSlot.Fijo);
            var horas = m.Ofrece.Select(o => o.Bloque).Distinct().Count();
            var materias = m.Ofrece.Select(o => o.IdMateria).Distinct().Count();
            var uso = horas > 0 ? (int)Math.Round(asignados * 100.0 / horas) : 0;

            var i = _grid.Rows.Add(m.Clave, m.Nombre, asignados, fijos, horas, materias, uso);
            if (asignados == 0) _grid.Rows[i].DefaultCellStyle.ForeColor = Color.Gray;
            else if (totalHoras > 0 && asignados >= totalHoras) _grid.Rows[i].DefaultCellStyle.BackColor = ColLleno;

            if (asignados == 0) sinClase++;
            if (totalHoras > 0 && asignados >= totalHoras) llenos++;
            suma += asignados;
            maximo = Math.Max(maximo, asignados);
        }

        var promedio = maestros.Count > 0 ? (double)suma / maestros.Count : 0;
        _lblResumen.Text = $"{maestros.Count} maestros activos · promedio {promedio:0.0} slots · máximo {maximo} · " +
                           $"{sinClase} sin asignaciones · {llenos} con las {totalHoras} horas ocupadas";

        _grid.Sort(_grid.Columns["Asignados"]!, ListSortDirection.Descending);
        _grid.ClearSelection();
    }

    private void Exportar()
    {
        using var dlg = new SaveFileDialog
        {
            Title = "Exportar carga por maestro",
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"carga_maestros_{_clavePeriodo.Replace(' ', '_')}.csv",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", _grid.Columns.Cast<DataGridViewColumn>().Select(c => Csv(c.HeaderText))));
            foreach (DataGridViewRow fila in _grid.Rows)
                sb.AppendLine(string.Join(",", fila.Cells.Cast<DataGridViewCell>().Select(c => Csv(Convert.ToString(c.Value)))));

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));   // con BOM: Excel respeta los acentos
            MessageBox.Show("Archivo guardado.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "No se pudo exportar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string Csv(string? valor)
    {
        valor ??= "";
        return valor.Contains(',') || valor.Contains('"') || valor.Contains('\n')
            ? "\"" + valor.Replace("\"", "\"\"") + "\""
            : valor;
    }
}
