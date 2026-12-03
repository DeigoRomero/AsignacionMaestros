/* ============================================================
   Pruebas_CrudMaterias.sql
   Prueba los procedimientos de 7_CrudMaterias.sql.

   Todo se ejecuta dentro de una transaccion que termina en ROLLBACK,
   asi que NO deja ningun dato en la base.
   Ejecutar completo y revisar la pestana "Messages" (Mensajes):
   cada prueba imprime PASS o FAIL.
   ============================================================ */

USE AsignacionMaestros;
GO

SET NOCOUNT ON;
BEGIN TRAN;

DECLARE @id1 INT, @id2 INT, @tmp INT, @err INT, @n INT, @nombre VARCHAR(100);

-- 1. Crear una materia valida
EXEC dbo.usp_Materia_Crear @Clave = 'ZZ_T1', @Nombre = 'Materia de prueba 1', @IdMateria = @id1 OUTPUT;
SET @n = (SELECT COUNT(*) FROM dbo.Materia WHERE IdMateria = @id1 AND Clave = 'ZZ_T1');
PRINT CASE WHEN @n = 1
           THEN 'PASS 1  Crear materia valida'
           ELSE 'FAIL 1  Crear materia valida' END;

-- 2. Crear con clave duplicada debe fallar con 50003
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Crear @Clave = 'ZZ_T1', @Nombre = 'Otra', @IdMateria = @tmp OUTPUT;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50003 THEN 'PASS 2  Rechaza clave duplicada'
           ELSE 'FAIL 2  Rechaza clave duplicada' END;

-- 3. Crear con clave vacia o solo espacios debe fallar con 50001
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Crear @Clave = '   ', @Nombre = 'Sin clave', @IdMateria = @tmp OUTPUT;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50001 THEN 'PASS 3  Rechaza clave vacia'
           ELSE 'FAIL 3  Rechaza clave vacia' END;

-- 4. Crear con nombre vacio debe fallar con 50002
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Crear @Clave = 'ZZ_T2', @Nombre = '', @IdMateria = @tmp OUTPUT;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50002 THEN 'PASS 4  Rechaza nombre vacio'
           ELSE 'FAIL 4  Rechaza nombre vacio' END;

-- 5. Clave demasiado larga (mas de 10) debe fallar con 50004
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Crear @Clave = 'CLAVE_MUY_LARGA', @Nombre = 'Larga', @IdMateria = @tmp OUTPUT;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50004 THEN 'PASS 5  Rechaza clave demasiado larga'
           ELSE 'FAIL 5  Rechaza clave demasiado larga' END;

-- 6. Obtener una materia existente y una que no existe (50005)
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Obtener @IdMateria = -1;
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50005 THEN 'PASS 6  Obtener inexistente da error'
           ELSE 'FAIL 6  Obtener inexistente da error' END;

-- 7. Actualizar nombre y clave
EXEC dbo.usp_Materia_Actualizar @IdMateria = @id1, @Clave = 'ZZ_T1B', @Nombre = '  Nombre nuevo  ';
SELECT @nombre = Nombre FROM dbo.Materia WHERE IdMateria = @id1 AND Clave = 'ZZ_T1B';
PRINT CASE WHEN @nombre = 'Nombre nuevo' THEN 'PASS 7  Actualizar (y recorta espacios)'
           ELSE 'FAIL 7  Actualizar (y recorta espacios)' END;

-- 8. Actualizar a la clave de OTRA materia debe fallar con 50003
EXEC dbo.usp_Materia_Crear @Clave = 'ZZ_T2', @Nombre = 'Materia de prueba 2', @IdMateria = @id2 OUTPUT;
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Actualizar @IdMateria = @id2, @Clave = 'ZZ_T1B', @Nombre = 'X';
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50003 THEN 'PASS 8  Actualizar rechaza clave de otra materia'
           ELSE 'FAIL 8  Actualizar rechaza clave de otra materia' END;

-- 9. Actualizar una materia con su propia clave (sin cambiarla) debe funcionar
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Actualizar @IdMateria = @id2, @Clave = 'ZZ_T2', @Nombre = 'Solo cambia el nombre';
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err IS NULL THEN 'PASS 9  Actualizar conservando la misma clave'
           ELSE 'FAIL 9  Actualizar conservando la misma clave' END;

-- 10. Listar con busqueda encuentra las materias de prueba
CREATE TABLE #Lista (IdMateria INT, Clave VARCHAR(10), Nombre VARCHAR(100),
                     ClasesEnUso INT, DisponibilidadesEnUso INT);
INSERT INTO #Lista EXEC dbo.usp_Materia_Listar @Buscar = 'ZZ_T';
SELECT @n = COUNT(*) FROM #Lista;
DROP TABLE #Lista;
PRINT CASE WHEN @n = 2 THEN 'PASS 10 Listar con busqueda'
           ELSE 'FAIL 10 Listar con busqueda' END;

-- 11. Eliminar una materia sin uso
EXEC dbo.usp_Materia_Eliminar @IdMateria = @id1;
SET @n = (SELECT COUNT(*) FROM dbo.Materia WHERE IdMateria = @id1);
PRINT CASE WHEN @n = 0
           THEN 'PASS 11 Eliminar materia sin uso'
           ELSE 'FAIL 11 Eliminar materia sin uso' END;

-- 12. Eliminar una que no existe debe fallar con 50005
SET @err = NULL;
BEGIN TRY
    EXEC dbo.usp_Materia_Eliminar @IdMateria = @id1;   -- ya se borro en la prueba 11
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH;
PRINT CASE WHEN @err = 50005 THEN 'PASS 12 Eliminar inexistente da error'
           ELSE 'FAIL 12 Eliminar inexistente da error' END;

-- 13. Eliminar una materia EN USO debe fallar con 50006 y no borrarla
--     (usa una materia real de la base; si la base esta vacia, se omite)
DECLARE @idUso INT;
SELECT TOP 1 @idUso = IdMateria FROM dbo.PaqueteMateria
ORDER BY IdMateria;
IF @idUso IS NULL
    SELECT TOP 1 @idUso = IdMateria FROM dbo.MaestroMateriaBloque ORDER BY IdMateria;

IF @idUso IS NULL
    PRINT 'SKIP 13 No hay materias en uso (cargar los scripts 2 o 4/5 para probar esto)';
ELSE
BEGIN
    SET @err = NULL;
    BEGIN TRY
        EXEC dbo.usp_Materia_Eliminar @IdMateria = @idUso;
    END TRY
    BEGIN CATCH
        SET @err = ERROR_NUMBER();
    END CATCH;
    SET @n = (SELECT COUNT(*) FROM dbo.Materia WHERE IdMateria = @idUso);
    PRINT CASE WHEN @err = 50006 AND @n = 1
               THEN 'PASS 13 No elimina una materia en uso'
               ELSE 'FAIL 13 No elimina una materia en uso' END;
END

ROLLBACK TRAN;   -- deshace todo: la base queda igual que antes
PRINT 'Fin de pruebas. Se hizo ROLLBACK, no se guardo nada.';
GO
