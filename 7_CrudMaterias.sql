/* ============================================================
   7_CrudMaterias.sql
   CRUD de la tabla Materia mediante procedimientos almacenados.

   - Se puede ejecutar varias veces (usa CREATE OR ALTER).
   - No modifica tablas ni datos existentes.
   - Requiere haber ejecutado antes el script 1 (esquema).
   Codigos de error propios (THROW):
     50001 clave vacia            50002 nombre vacio
     50003 clave duplicada        50004 clave o nombre demasiado largo
     50005 materia no existe      50006 materia en uso (no se borra)
     50007 referencia en otra tabla (p. ej. bitacora)
   ============================================================ */

USE AsignacionMaestros;
GO

/* ---------- CREAR ---------- */
CREATE OR ALTER PROCEDURE dbo.usp_Materia_Crear
    @Clave     VARCHAR(100),
    @Nombre    VARCHAR(200),
    @IdMateria INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @Clave  = LTRIM(RTRIM(ISNULL(@Clave,  '')));
    SET @Nombre = LTRIM(RTRIM(ISNULL(@Nombre, '')));

    IF @Clave  = '' THROW 50001, N'La clave de la materia no puede estar vacia.', 1;
    IF @Nombre = '' THROW 50002, N'El nombre de la materia no puede estar vacio.', 1;
    IF LEN(@Clave) > 10 OR LEN(@Nombre) > 100
        THROW 50004, N'La clave admite maximo 10 caracteres y el nombre maximo 100.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Materia WHERE Clave = @Clave)
        THROW 50003, N'Ya existe una materia con esa clave.', 1;

    INSERT INTO dbo.Materia (Clave, Nombre)
    VALUES (@Clave, @Nombre);

    SET @IdMateria = SCOPE_IDENTITY();
END
GO

/* ---------- LISTAR (con busqueda opcional) ---------- */
-- Ademas de los datos, muestra cuantas clases y disponibilidades usan
-- cada materia, para saber cuales se pueden eliminar.
CREATE OR ALTER PROCEDURE dbo.usp_Materia_Listar
    @Buscar VARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT m.IdMateria,
           m.Clave,
           m.Nombre,
           (SELECT COUNT(*) FROM dbo.PaqueteMateria pm
             WHERE pm.IdMateria = m.IdMateria)          AS ClasesEnUso,
           (SELECT COUNT(*) FROM dbo.MaestroMateriaBloque mmb
             WHERE mmb.IdMateria = m.IdMateria)         AS DisponibilidadesEnUso
    FROM   dbo.Materia m
    WHERE  @Buscar IS NULL
        OR LTRIM(RTRIM(@Buscar)) = ''
        OR m.Clave  LIKE '%' + LTRIM(RTRIM(@Buscar)) + '%'
        OR m.Nombre LIKE '%' + LTRIM(RTRIM(@Buscar)) + '%'
    ORDER BY m.Clave;
END
GO

/* ---------- OBTENER UNA ---------- */
CREATE OR ALTER PROCEDURE dbo.usp_Materia_Obtener
    @IdMateria INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Materia WHERE IdMateria = @IdMateria)
        THROW 50005, N'La materia no existe.', 1;

    SELECT IdMateria, Clave, Nombre
    FROM   dbo.Materia
    WHERE  IdMateria = @IdMateria;
END
GO

/* ---------- ACTUALIZAR ---------- */
CREATE OR ALTER PROCEDURE dbo.usp_Materia_Actualizar
    @IdMateria INT,
    @Clave     VARCHAR(100),
    @Nombre    VARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;

    SET @Clave  = LTRIM(RTRIM(ISNULL(@Clave,  '')));
    SET @Nombre = LTRIM(RTRIM(ISNULL(@Nombre, '')));

    IF NOT EXISTS (SELECT 1 FROM dbo.Materia WHERE IdMateria = @IdMateria)
        THROW 50005, N'La materia no existe.', 1;
    IF @Clave  = '' THROW 50001, N'La clave de la materia no puede estar vacia.', 1;
    IF @Nombre = '' THROW 50002, N'El nombre de la materia no puede estar vacio.', 1;
    IF LEN(@Clave) > 10 OR LEN(@Nombre) > 100
        THROW 50004, N'La clave admite maximo 10 caracteres y el nombre maximo 100.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Materia
               WHERE Clave = @Clave AND IdMateria <> @IdMateria)
        THROW 50003, N'Ya existe otra materia con esa clave.', 1;

    UPDATE dbo.Materia
    SET    Clave = @Clave,
           Nombre = @Nombre
    WHERE  IdMateria = @IdMateria;
END
GO

/* ---------- ELIMINAR ---------- */
-- Nunca borra en cascada: si la materia esta en uso, avisa cuanto y se detiene.
CREATE OR ALTER PROCEDURE dbo.usp_Materia_Eliminar
    @IdMateria INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Materia WHERE IdMateria = @IdMateria)
        THROW 50005, N'La materia no existe.', 1;

    DECLARE @Clases INT, @Disp INT, @Msg NVARCHAR(400);

    SELECT @Clases = COUNT(*) FROM dbo.PaqueteMateria        WHERE IdMateria = @IdMateria;
    SELECT @Disp   = COUNT(*) FROM dbo.MaestroMateriaBloque  WHERE IdMateria = @IdMateria;

    IF @Clases > 0 OR @Disp > 0
    BEGIN
        SET @Msg = CONCAT(N'No se puede eliminar: la materia esta en uso en ',
                          @Clases, N' clase(s) y ', @Disp, N' disponibilidad(es).');
        THROW 50006, @Msg, 1;
    END

    BEGIN TRY
        DELETE FROM dbo.Materia WHERE IdMateria = @IdMateria;
    END TRY
    BEGIN CATCH
        -- 547 = violacion de llave foranea (otra tabla, p. ej. la bitacora, la usa)
        IF ERROR_NUMBER() = 547
            THROW 50007, N'No se puede eliminar: otra tabla (por ejemplo la bitacora) hace referencia a esta materia.', 1;
        THROW;
    END CATCH
END
GO
