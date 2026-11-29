namespace AsignacionMaestros.Forms;

/// <summary>Créditos del proyecto: materia, grupo e integrantes del equipo.</summary>
public sealed class FrmCreditos : Form
{
    private static readonly Color ColFondo = Color.FromArgb(227, 237, 247);
    private static readonly Color ColTexto = Color.FromArgb(35, 55, 80);

    private static readonly (string Nombre, string Matricula)[] Integrantes =
    {
        ("Aguilera Beltran Krizia Monserrat", "24212693"),
        ("Alvarez Ibarra Renan", "24212684"),
        ("Esquer Martinez Angie Lizbeth", "24212676"),
        ("Hernandez Mancilla Isis Vanessa", "24212707"),
        ("Matus Gonzalez Brandon", "24212601"),
        ("Nieblas Rangel Amira Hazel", "24212698"),
        ("Romero Benitez Diego Javier", "24212677"),
        ("Serna Sauceda Jocelyn", "24212709"),
        ("Valencia Monroy Dulce Maria", "24212695"),
    };

    public FrmCreditos()
    {
        Text = "Créditos";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 440);
        BackColor = ColFondo;
        Font = new Font("Segoe UI", 10f);

        var titulo = new Label
        {
            Text = "Taller de Base de Datos",
            Left = 20, Top = 18, Width = 480, Height = 34,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = ColTexto,
        };
        var grupo = new Label
        {
            Text = "Grupo SC5A", Left = 20, Top = 54, Width = 480, Height = 26,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = ColTexto,
        };
        var proyecto = new Label
        {
            Text = "Proyecto: Asignación de maestros", Left = 20, Top = 82, Width = 480, Height = 24,
            ForeColor = ColTexto,
        };
        var encabezado = new Label
        {
            Text = "Integrantes del equipo", Left = 20, Top = 120, Width = 480, Height = 26,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = ColTexto,
        };

        var lista = new ListView
        {
            Left = 20, Top = 150, Width = 480, Height = 220,
            View = View.Details, FullRowSelect = false, HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, HideSelection = true,
        };
        lista.Columns.Add("Nombre", 330);
        lista.Columns.Add("No. Control", 130);
        foreach (var (nombre, matricula) in Integrantes)
            lista.Items.Add(new ListViewItem(new[] { nombre, matricula }));

        var btnCerrar = new Button
        {
            Text = "Cerrar", DialogResult = DialogResult.OK, Left = 416, Top = 390, Width = 84, Height = 32,
        };

        Controls.AddRange(new Control[] { titulo, grupo, proyecto, encabezado, lista, btnCerrar });
        AcceptButton = btnCerrar;
        CancelButton = btnCerrar;
    }
}
