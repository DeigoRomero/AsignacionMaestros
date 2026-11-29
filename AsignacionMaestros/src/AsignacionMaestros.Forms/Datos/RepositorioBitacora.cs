using System.Data;
using Microsoft.Data.SqlClient;

namespace AsignacionMaestros.Forms.Datos;

/// <summary>Un movimiento de la bitácora, ya con nombres legibles. Los maestros pueden ser null (slot sin maestro, o maestro eliminado).</summary>
public sealed record BitacoraFila(
    long Id, DateTime Fecha, string Origen, string Usuario, string Slot,
    string? MaestroAntes, string? MaestroDespues, string EstadoAntes, string EstadoDespues);

/// <summary>Solo lectura de BitacoraAsignacion. Va aparte de Repositorio para no mezclar cambios.</summary>
public sealed class RepositorioBitacora
{
    /// <summary>Máximo de filas que se traen a la vez (las más recientes).</summary>
    public const int Limite = 3000;

    private readonly string _cadena;
    public RepositorioBitacora(string cadena) => _cadena = cadena;

    private SqlConnection Abrir()
    {
        var cn = new SqlConnection(_cadena);
        cn.Open();
        return cn;
    }

    public List<string> Origenes()
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand("SELECT DISTINCT Origen FROM BitacoraAsignacion ORDER BY Origen", cn);
        using var rd = cmd.ExecuteReader();
        var lista = new List<string>();
        while (rd.Read()) lista.Add(rd.GetString(0));
        return lista;
    }

    /// <summary>
    /// Trae los movimientos más recientes del periodo, con filtros opcionales (null = sin filtro).
    /// "texto" busca en paquete, materia y maestros, ignorando mayúsculas y acentos.
    /// Total = cuántos movimientos cumplen los filtros, aunque solo se devuelvan los últimos "Limite".
    /// </summary>
    public (List<BitacoraFila> Filas, int Total) Consultar(
        int idPeriodo, string? origen, string? texto, DateTime? desde, DateTime? hasta)
    {
        const string sql = @"
SELECT TOP (@limite)
       b.IdBitacora, b.Fecha, b.Origen, b.Usuario,
       p.Clave, ma.Nombre,
       LEFT(CONVERT(varchar(8), bl.HoraInicio, 108), 2) + '-' + LEFT(CONVERT(varchar(8), bl.HoraFin, 108), 2),
       ant.Clave + N' · ' + ant.Nombre,
       nue.Clave + N' · ' + nue.Nombre,
       b.EstadoAnterior, b.EstadoNuevo,
       COUNT(*) OVER ()
FROM   BitacoraAsignacion b
JOIN   PaqueteMateria pm ON pm.IdPaqueteMateria = b.IdPaqueteMateria
JOIN   Paquete p  ON p.IdPaquete  = pm.IdPaquete
JOIN   Materia ma ON ma.IdMateria = pm.IdMateria
JOIN   Bloque  bl ON bl.IdBloque  = b.IdBloqueNuevo
LEFT JOIN Maestro ant ON ant.IdMaestro = b.IdMaestroAnterior
LEFT JOIN Maestro nue ON nue.IdMaestro = b.IdMaestroNuevo
WHERE  pm.IdPeriodo = @per
  AND (@origen IS NULL OR b.Origen = @origen)
  AND (@desde  IS NULL OR b.Fecha >= @desde)
  AND (@hasta  IS NULL OR b.Fecha <  @hasta)
  AND (@q IS NULL OR
       (p.Clave + N' ' + ma.Nombre + N' '
        + ISNULL(ant.Clave + N' ' + ant.Nombre, N'') + N' '
        + ISNULL(nue.Clave + N' ' + nue.Nombre, N'')) COLLATE Latin1_General_CI_AI LIKE @q)
ORDER  BY b.IdBitacora DESC";

        using var cn = Abrir();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@limite", SqlDbType.Int).Value = Limite;
        cmd.Parameters.Add("@per", SqlDbType.Int).Value = idPeriodo;
        cmd.Parameters.Add("@origen", SqlDbType.NVarChar, 30).Value = (object?)origen ?? DBNull.Value;
        cmd.Parameters.Add("@desde", SqlDbType.DateTime2).Value = (object?)desde ?? DBNull.Value;
        cmd.Parameters.Add("@hasta", SqlDbType.DateTime2).Value = (object?)hasta ?? DBNull.Value;
        cmd.Parameters.Add("@q", SqlDbType.NVarChar, 200).Value =
            string.IsNullOrWhiteSpace(texto) ? DBNull.Value : "%" + EscaparLike(texto.Trim()) + "%";

        var filas = new List<BitacoraFila>();
        var total = 0;
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            total = rd.GetInt32(11);
            filas.Add(new BitacoraFila(
                Id: rd.GetInt64(0),
                Fecha: rd.GetDateTime(1),
                Origen: rd.GetString(2),
                Usuario: rd.GetString(3),
                Slot: $"{rd.GetString(4)} · {rd.GetString(5)} · {rd.GetString(6)}",
                MaestroAntes: rd.IsDBNull(7) ? null : rd.GetString(7),
                MaestroDespues: rd.IsDBNull(8) ? null : rd.GetString(8),
                EstadoAntes: rd.GetString(9),
                EstadoDespues: rd.GetString(10)));
        }
        return (filas, total);
    }

    // Para que % _ [ escritos por el usuario se busquen como texto normal en el LIKE.
    private static string EscaparLike(string s) =>
        s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
}
