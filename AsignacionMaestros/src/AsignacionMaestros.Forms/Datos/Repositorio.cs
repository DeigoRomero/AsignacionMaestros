using AsignacionMaestros.Core;
using Microsoft.Data.SqlClient;

namespace AsignacionMaestros.Forms.Datos;

public sealed record PeriodoItem(int Id, string Clave)
{
    public override string ToString() => Clave;   // lo que muestra el ComboBox
}

public sealed record MateriaItem(int Id, string Clave, string Nombre);
public sealed record BloqueItem(int Id, string Etiqueta);   // ej. (1, "08-09")

/// <summary>Único lugar que habla con SQL Server. El resto de la app usa solo el Core.</summary>
public sealed class Repositorio
{
    private readonly string _cadena;
    public Repositorio(string cadena) => _cadena = cadena;

    private SqlConnection Abrir()
    {
        var cn = new SqlConnection(_cadena);
        cn.Open();
        return cn;
    }

    public List<PeriodoItem> Periodos()
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand("SELECT IdPeriodo, Clave FROM Periodo ORDER BY IdPeriodo", cn);
        using var rd = cmd.ExecuteReader();
        var lista = new List<PeriodoItem>();
        while (rd.Read()) lista.Add(new PeriodoItem(rd.GetInt32(0), rd.GetString(1)));
        return lista;
    }

    public List<MateriaItem> CargarMaterias()
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand("SELECT IdMateria, Clave, Nombre FROM Materia ORDER BY Clave", cn);
        using var rd = cmd.ExecuteReader();
        var lista = new List<MateriaItem>();
        while (rd.Read()) lista.Add(new MateriaItem(rd.GetInt32(0), rd.GetString(1), rd.GetString(2)));
        return lista;
    }

    public List<BloqueItem> CargarBloques()
    {
        const string sql = @"
SELECT IdBloque,
       LEFT(CONVERT(varchar(8), HoraInicio, 108), 2) + '-' + LEFT(CONVERT(varchar(8), HoraFin, 108), 2)
FROM   Bloque ORDER BY IdBloque";
        using var cn = Abrir();
        using var cmd = new SqlCommand(sql, cn);
        using var rd = cmd.ExecuteReader();
        var lista = new List<BloqueItem>();
        while (rd.Read()) lista.Add(new BloqueItem(rd.GetByte(0), rd.GetString(1)));   // TINYINT -> byte
        return lista;
    }

    public List<Slot> CargarSlots(int idPeriodo)
    {
        const string sql = @"
SELECT pm.IdPaqueteMateria, p.Clave, ma.IdMateria, ma.Nombre, pm.IdBloque,
       LEFT(CONVERT(varchar(8), b.HoraInicio, 108), 2) + '-' + LEFT(CONVERT(varchar(8), b.HoraFin, 108), 2),
       pm.IdMaestro, pm.Estado, pm.MotivoPendiente
FROM   PaqueteMateria pm
JOIN   Paquete p  ON p.IdPaquete  = pm.IdPaquete
JOIN   Materia ma ON ma.IdMateria = pm.IdMateria
JOIN   Bloque  b  ON b.IdBloque   = pm.IdBloque
WHERE  pm.IdPeriodo = @per
ORDER  BY p.Grado, p.Grupo, pm.IdBloque";

        using var cn = Abrir();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@per", idPeriodo);
        using var rd = cmd.ExecuteReader();
        var lista = new List<Slot>();
        while (rd.Read())
            lista.Add(new Slot
            {
                Id = rd.GetInt32(0),
                Paquete = rd.GetString(1),
                IdMateria = rd.GetInt32(2),
                Materia = rd.GetString(3),
                Bloque = rd.GetByte(4),                       // TINYINT -> byte
                Hora = rd.GetString(5),
                IdMaestro = rd.IsDBNull(6) ? null : rd.GetInt32(6),
                Estado = Enum.Parse<EstadoSlot>(rd.GetString(7)),
                Motivo = rd.IsDBNull(8) ? null : rd.GetString(8),
            });
        return lista;
    }

    public List<Maestro> CargarMaestros(int idPeriodo)
    {
        using var cn = Abrir();
        var porId = new Dictionary<int, Maestro>();

        using (var cmd = new SqlCommand("SELECT IdMaestro, Clave, Nombre FROM Maestro WHERE Activo = 1 ORDER BY Clave", cn))
        using (var rd = cmd.ExecuteReader())
            while (rd.Read())
                porId[rd.GetInt32(0)] = new Maestro { Id = rd.GetInt32(0), Clave = rd.GetString(1), Nombre = rd.GetString(2) };

        using (var cmd = new SqlCommand(
            "SELECT IdMaestro, IdMateria, IdBloque FROM MaestroMateriaBloque WHERE IdPeriodo = @per", cn))
        {
            cmd.Parameters.AddWithValue("@per", idPeriodo);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
                if (porId.TryGetValue(rd.GetInt32(0), out var m))
                    m.Ofrece.Add((rd.GetInt32(1), rd.GetByte(2)));
        }
        return porId.Values.ToList();
    }

    /// <summary>
    /// Guarda solo lo que cambió, en una transacción. En dos fases: primero se sueltan los maestros
    /// de los slots que se mueven y luego se asignan los nuevos; así el índice único
    /// (maestro, hora) nunca choca mientras se reacomoda (por ejemplo, en un intercambio).
    /// </summary>
    public void GuardarCambios(IEnumerable<CambioPropuesto> cambios, string origen)
    {
        var lista = cambios.ToList();
        if (lista.Count == 0) return;

        using var cn = Abrir();
        using var tx = cn.BeginTransaction();

        Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = @o", ("@o", origen));

        foreach (var c in lista.Where(c => c.CambiaMaestro && c.MaestroAnterior != null))
            Ejecutar(cn, tx,
                "UPDATE PaqueteMateria SET IdMaestro = NULL, Estado = 'Pendiente' WHERE IdPaqueteMateria = @id",
                ("@id", c.IdSlot));

        foreach (var c in lista)
            Ejecutar(cn, tx,
                "UPDATE PaqueteMateria SET IdMaestro = @m, Estado = @e, MotivoPendiente = @mot WHERE IdPaqueteMateria = @id",
                ("@m", c.MaestroNuevo), ("@e", c.EstadoNuevo.ToString()), ("@mot", c.MotivoNuevo), ("@id", c.IdSlot));

        tx.Commit();
    }

    /// <summary>
    /// Quita todos los maestros de los slots del periodo (también los Fijo) y los deja Pendiente.
    /// Si se pide, borra además la disponibilidad (materia + hora que ofrece cada maestro).
    /// Primero va lo de los slots: la llave foránea no deja borrar disponibilidad mientras alguien la use.
    /// </summary>
    public (int Asignaciones, int Disponibilidad) LimpiarPeriodo(int idPeriodo, bool incluirDisponibilidad)
    {
        using var cn = Abrir();
        using var tx = cn.BeginTransaction();

        Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = N'Limpieza'");

        int asignaciones;
        using (var cmd = new SqlCommand(@"
UPDATE PaqueteMateria
SET    IdMaestro = NULL, Estado = 'Pendiente', MotivoPendiente = NULL
WHERE  IdPeriodo = @per AND (IdMaestro IS NOT NULL OR MotivoPendiente IS NOT NULL)", cn, tx))
        {
            cmd.Parameters.AddWithValue("@per", idPeriodo);
            asignaciones = cmd.ExecuteNonQuery();
        }

        var disponibilidad = 0;
        if (incluirDisponibilidad)
            using (var cmd = new SqlCommand("DELETE FROM MaestroMateriaBloque WHERE IdPeriodo = @per", cn, tx))
            {
                cmd.Parameters.AddWithValue("@per", idPeriodo);
                disponibilidad = cmd.ExecuteNonQuery();
            }

        tx.Commit();
        return (asignaciones, disponibilidad);
    }

    private static void Ejecutar(SqlConnection cn, SqlTransaction tx, string sql, params (string Nombre, object? Valor)[] ps)
    {
        using var cmd = new SqlCommand(sql, cn, tx);
        foreach (var (nombre, valor) in ps)
            cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    // =========================================================================
    // MÉTODOS CRUD PARA MAESTROS Y SU DISPONIBILIDAD
    // =========================================================================

    public sealed record MaestroCrudDto(
        int Id,
        string Clave,
        string Nombre,
        bool Activo,
        HashSet<(int IdMateria, int Bloque)> Ofrece);

    public List<MaestroCrudDto> CargarTodosLosMaestros(int idPeriodo)
    {
        using var cn = Abrir();
        var lista = new List<MaestroCrudDto>();
        var mapa = new Dictionary<int, HashSet<(int, int)>>();

        using (var cmd = new SqlCommand(
            "SELECT IdMaestro, Clave, Nombre, Activo FROM Maestro ORDER BY Clave", cn))
        using (var rd = cmd.ExecuteReader())
        {
            while (rd.Read())
            {
                int id = rd.GetInt32(0);
                var set = new HashSet<(int, int)>();
                mapa[id] = set;
                lista.Add(new MaestroCrudDto(id, rd.GetString(1), rd.GetString(2), rd.GetBoolean(3), set));
            }
        }

        using (var cmd = new SqlCommand(
            "SELECT IdMaestro, IdMateria, IdBloque FROM MaestroMateriaBloque WHERE IdPeriodo = @per", cn))
        {
            cmd.Parameters.AddWithValue("@per", idPeriodo);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                if (mapa.TryGetValue(rd.GetInt32(0), out var set))
                    set.Add((rd.GetInt32(1), rd.GetByte(2)));
            }
        }

        return lista;
    }

    public string SugerirSiguienteClaveMaestro()
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand(
            "SELECT MAX(TRY_CAST(SUBSTRING(Clave, 4, 10) AS INT)) FROM Maestro WHERE Clave LIKE 'DOC[0-9]%'", cn);
        var res = cmd.ExecuteScalar();
        int sig = (res == null || res == DBNull.Value) ? 1 : Convert.ToInt32(res) + 1;
        return $"DOC{sig:D3}";
    }

    public void GuardarMaestroCompleto(
        int idPeriodo,
        int? idMaestro,
        string clave,
        string nombre,
        bool activo,
        HashSet<(int IdMateria, int Bloque)> nuevaOferta)
    {
        using var cn = Abrir();
        using var tx = cn.BeginTransaction();

        int idActual;
        var ofertaAnterior = new HashSet<(int IdMateria, int Bloque)>();

        if (idMaestro is null)
        {
            // CREAR (INSERT)
            using var cmdIns = new SqlCommand(@"
                INSERT INTO Maestro (Clave, Nombre, Activo)
                OUTPUT INSERTED.IdMaestro
                VALUES (@clave, @nombre, @activo);", cn, tx);
            cmdIns.Parameters.AddWithValue("@clave", clave.Trim());
            cmdIns.Parameters.AddWithValue("@nombre", nombre.Trim());
            cmdIns.Parameters.AddWithValue("@activo", activo);
            idActual = (int)cmdIns.ExecuteScalar()!;
        }
        else
        {
            // ACTUALIZAR (UPDATE)
            idActual = idMaestro.Value;
            using (var cmdUpd = new SqlCommand(@"
                UPDATE Maestro
                SET Clave = @clave, Nombre = @nombre, Activo = @activo
                WHERE IdMaestro = @id;", cn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@clave", clave.Trim());
                cmdUpd.Parameters.AddWithValue("@nombre", nombre.Trim());
                cmdUpd.Parameters.AddWithValue("@activo", activo);
                cmdUpd.Parameters.AddWithValue("@id", idActual);
                cmdUpd.ExecuteNonQuery();
            }

            // Leer oferta anterior en este periodo para detectar qué se quitó
            using var cmdPrev = new SqlCommand(
                "SELECT IdMateria, IdBloque FROM MaestroMateriaBloque WHERE IdPeriodo = @per AND IdMaestro = @id",
                cn, tx);
            cmdPrev.Parameters.AddWithValue("@per", idPeriodo);
            cmdPrev.Parameters.AddWithValue("@id", idActual);
            using var rd = cmdPrev.ExecuteReader();
            while (rd.Read())
                ofertaAnterior.Add((rd.GetInt32(0), rd.GetByte(1)));
        }

        // 1) Si se quitaron celdas de disponibilidad, liberar sus slots y registrar en bitácora
        var quitadas = ofertaAnterior.Except(nuevaOferta).ToList();
        if (quitadas.Count > 0)
        {
            Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = N'CambioDisponibilidad'");
            foreach (var (idMat, bloque) in quitadas)
            {
                Ejecutar(cn, tx, @"
                    UPDATE PaqueteMateria
                    SET    IdMaestro = NULL,
                           Estado = 'Pendiente',
                           MotivoPendiente = 'El maestro quitó su disponibilidad desde el catálogo'
                    WHERE  IdPeriodo = @per AND IdMaestro = @m AND IdBloque = @b AND IdMateria = @mat;",
                    ("@per", idPeriodo), ("@m", idActual), ("@b", (byte)bloque), ("@mat", idMat));

                Ejecutar(cn, tx, @"
                    DELETE FROM MaestroMateriaBloque
                    WHERE  IdPeriodo = @per AND IdMaestro = @m AND IdBloque = @b AND IdMateria = @mat;",
                    ("@per", idPeriodo), ("@m", idActual), ("@b", (byte)bloque), ("@mat", idMat));
            }
            Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = NULL");
        }

        // 2) Si el maestro se marcó como Inactivo, liberar sus slots asignados en este periodo
        if (!activo)
        {
            Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = N'BajaMaestro'");
            Ejecutar(cn, tx, @"
                UPDATE PaqueteMateria
                SET    IdMaestro = NULL,
                       Estado = 'Pendiente',
                       MotivoPendiente = 'Maestro dado de baja (Inactivo)'
                WHERE  IdMaestro = @m;",
                ("@per", idPeriodo), ("@m", idActual));
            Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = NULL");
        }

        // 3) Insertar las nuevas celdas de disponibilidad
        var agregadas = nuevaOferta.Except(ofertaAnterior).ToList();
        foreach (var (idMat, bloque) in agregadas)
        {
            Ejecutar(cn, tx, @"
                INSERT INTO MaestroMateriaBloque (IdPeriodo, IdMaestro, IdMateria, IdBloque)
                VALUES (@per, @m, @mat, @b);",
                ("@per", idPeriodo), ("@m", idActual), ("@mat", idMat), ("@b", (byte)bloque));
        }

        tx.Commit();
    }

    public void CambiarEstadoActivoMaestro(int idPeriodo, int idMaestro, bool nuevoActivo)
    {
        using var cn = Abrir();
        using var tx = cn.BeginTransaction();

        Ejecutar(cn, tx, "UPDATE Maestro SET Activo = @act WHERE IdMaestro = @id",
            ("@act", nuevoActivo), ("@id", idMaestro));

        if (!nuevoActivo)
        {
            Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = N'BajaMaestro'");
            Ejecutar(cn, tx, @"
                UPDATE PaqueteMateria
                SET    IdMaestro = NULL,
                       Estado = 'Pendiente',
                       MotivoPendiente = 'Maestro dado de baja (Inactivo)'
                WHERE IdMaestro = @m;",
                ("@per", idPeriodo), ("@m", idMaestro));
            Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = NULL");
        }

        tx.Commit();
    }

    public void EliminarMaestroDefinitivo(int idMaestro)
    {
        using var cn = Abrir();
        using var tx = cn.BeginTransaction();

        Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = N'EliminacionDirecta'");

        // 1) Soltar sus slots (el trigger anota esto en la bitácora)
        Ejecutar(cn, tx, @"
        UPDATE PaqueteMateria
        SET    IdMaestro = NULL,
               Estado = 'Pendiente',
               MotivoPendiente = 'Maestro eliminado del catálogo'
        WHERE  IdMaestro = @id;", ("@id", idMaestro));

        // 2) La bitácora conserva el historial de los slots, pero ya sin apuntar a este maestro.
        //    Va después del paso 1, porque ese UPDATE es el que genera filas nuevas.
        Ejecutar(cn, tx, "UPDATE BitacoraAsignacion SET IdMaestroAnterior = NULL WHERE IdMaestroAnterior = @id;", ("@id", idMaestro));
        Ejecutar(cn, tx, "UPDATE BitacoraAsignacion SET IdMaestroNuevo = NULL WHERE IdMaestroNuevo = @id;", ("@id", idMaestro));

        // 3) Su disponibilidad y 4) el maestro
        Ejecutar(cn, tx, "DELETE FROM MaestroMateriaBloque WHERE IdMaestro = @id;", ("@id", idMaestro));
        Ejecutar(cn, tx, "DELETE FROM Maestro WHERE IdMaestro = @id;", ("@id", idMaestro));

        Ejecutar(cn, tx, "EXEC sp_set_session_context @key = N'Origen', @value = NULL");
        tx.Commit();
    }
}
