/* Vista para el horario por maestro.
   Correr UNA VEZ en la base AsignacionMaestros (cada integrante en su propio SQL Server).
   Se puede volver a correr sin problema: CREATE OR ALTER no falla si la vista ya existe.

   Una fila = una clase asignada: qué maestro, a qué hora, a qué grupo y qué materia.
   Los slots pendientes (sin maestro) no salen, porque no pertenecen al horario de nadie. */

USE AsignacionMaestros
GO

CREATE OR ALTER VIEW vw_HorarioMaestro AS
SELECT pm.IdPeriodo,
       m.IdMaestro,
       m.Clave   AS ClaveMaestro,
       m.Nombre  AS NombreMaestro,
       pm.IdBloque,
       b.HoraInicio,
       b.HoraFin,
       p.Clave   AS Paquete,
       ma.Clave  AS ClaveMateria,
       ma.Nombre AS Materia,
       pm.Estado
FROM   PaqueteMateria pm
JOIN   Maestro m  ON m.IdMaestro  = pm.IdMaestro
JOIN   Paquete p  ON p.IdPaquete  = pm.IdPaquete
JOIN   Materia ma ON ma.IdMateria = pm.IdMateria
JOIN   Bloque  b  ON b.IdBloque   = pm.IdBloque;
GO

/* Prueba rápida (cambia la clave por la de un maestro con clases):
   SELECT * FROM vw_HorarioMaestro WHERE ClaveMaestro = 'DOC013' ORDER BY IdBloque; */
