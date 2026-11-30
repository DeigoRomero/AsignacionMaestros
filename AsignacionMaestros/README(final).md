# AsignacionMaestros

Aplicación de escritorio para asignar maestros a las materias de cada grupo, respetando las materias y horas que cada maestro ofrece y evitando que tenga dos clases a la misma hora.

Está hecha en C# con Windows Forms y SQL Server, como proyecto de **Taller de Base de Datos, grupo SC5A**.

## Funciones

- Asignación automática de maestros, con vista previa antes de aplicar los cambios.
- Cambios manuales: asignar, intercambiar, reemplazar o quitar un maestro.
- Alta, edición, baja y eliminación de maestros.
- Captura de la disponibilidad de cada maestro (materia y hora) por periodo.
- Consulta de disponibilidad, horario por maestro y carga por maestro (exportable a CSV).
- Bitácora de cambios con filtros por origen, texto y fechas.
- Filtros por maestro, materia, paquete (grupo), hora y estado.

## Requisitos

- Windows.
- SQL Server 2016 SP1 o posterior (por ejemplo, SQL Server Express).
- SQL Server Management Studio (SSMS) u otra herramienta para ejecutar los scripts.
- Visual Studio 2022, versión 17.8 o posterior, con la carga de trabajo **Desarrollo de escritorio de .NET**.
- SDK de .NET 8.
- Conexión a internet la primera vez, para descargar el paquete `Microsoft.Data.SqlClient` (5.2.2).

> **Nota:** el soporte oficial de .NET 8 terminó el 10 de noviembre de 2026.

## Instalación

### 1. Descargar el proyecto

```bash
git clone https://github.com/DeigoRomero/AsignacionMaestros.git
cd AsignacionMaestros
```

También se puede usar **Code → Download ZIP** en GitHub.

### 2. Crear la base de datos

Usar los scripts numerados de la **carpeta principal**. Abrirlos en SSMS y ejecutarlos completos, uno por uno, en el orden de la opción que se elija.

| Opción | Orden | Qué carga |
|---|---|---|
| Demostración | 1 → 2 → 3 → 6 | 10 maestros, 6 grupos y 24 clases por asignar |
| Datos completos | 1 → 3 → 4 → 5 → 6 | 85 maestros, 19 grupos y 112 clases por asignar |

| Script | Para qué sirve |
|---|---|
| `1_EsquemaProyectoFinalBD.sql` | Crea la base `AsignacionMaestros` (si no existe), sus tablas, un índice y una vista |
| `2_DatosEjemplo.sql` | Carga los datos de demostración |
| `3_CambiosHorario.sql` | Crea la bitácora, su trigger y un procedimiento almacenado |
| `4_DatosReales.sql` | Reemplaza los datos y carga el periodo, las materias y los maestros |
| `5_Disponibilidad.sql` | Carga los grupos, sus horarios y la disponibilidad completa |
| `6_VistaHorarioMaestro.sql` | Crea la vista que usa **Horario por maestro** |

> **Advertencia:** los scripts 4 y 5 borran información. El 4 borra los datos de las tablas, incluida la bitácora. El 5 borra grupos, horarios, asignaciones, disponibilidad y bitácora. No ejecutarlos sobre datos que se deseen conservar.

Los scripts 1, 2 y 3 están pensados para ejecutarse una sola vez sobre una instalación nueva.

La carpeta `AsignacionMaestros/sql/` contiene otra versión de los scripts, que no incluye los pasos 5 y 6. **No mezclarla con los de la carpeta principal.**

### 3. Configurar la conexión

Abrir este archivo:

```text
AsignacionMaestros/src/AsignacionMaestros.Forms/Datos/Configuracion.cs
```

La configuración incluida usa una instancia local de SQL Server Express con autenticación de Windows:

```csharp
public const string CadenaConexion =
    "Server=localhost\\SQLEXPRESS;Database=AsignacionMaestros;Trusted_Connection=True;TrustServerCertificate=True;";
```

Si el servidor tiene otro nombre, cambiar el valor de `Server`. Por ejemplo, para una instancia predeterminada local, usar `Server=localhost`. En una cadena de C# como esta, la diagonal invertida se escribe doble (`\\`).

`TrustServerCertificate=True` sirve para desarrollo local; no se recomienda en producción. No subir contraseñas al repositorio.

### 4. Ejecutar

1. Abrir `AsignacionMaestros/AsignacionMaestros.sln` en Visual Studio 2022.
2. En el Explorador de soluciones, hacer clic derecho en **AsignacionMaestros.Forms** y elegir **Establecer como proyecto de inicio**.
3. Presionar **F5**.

## Uso

### Flujo básico

1. Elegir el **Periodo**.
2. En el menú lateral, entrar a **Maestros → Gestionar maestros** para revisar los maestros y su disponibilidad.
3. Presionar **Asignar automáticamente**.
4. Revisar la vista previa y presionar **Aplicar** para guardar.
5. En las clases que queden pendientes, pasar el cursor sobre **Pendiente** para ver el motivo.

Con los datos de demostración sin modificar, el resultado esperado es de **19 clases asignadas y 5 pendientes**.

### Botones principales

| Botón | Qué hace |
|---|---|
| **Asignar automáticamente** | Intenta cubrir las clases pendientes sin cambiar las ya asignadas |
| **Reoptimizar todo** | Recalcula las asignaciones que no están fijas; puede cambiar maestros |
| **Asignar maestro** | Abre el cambio manual de la tarjeta seleccionada |
| **Reiniciar todo** | Quita los maestros de todas las clases del periodo, **incluidas las fijas**. Permite borrar también la disponibilidad del periodo |
| **Recarga** | Vuelve a leer los datos de la base |

### Estados de una clase

| Estado | Significado |
|---|---|
| **Pendiente** | No tiene maestro |
| **Asignado** | Tiene un maestro que puede cambiar al reoptimizar |
| **Fijo** | Se decidió a mano; la asignación automática no lo cambia |

Una asignación fija sí puede cambiar con una edición manual, un reinicio, o si el maestro se elimina, se da de baja o deja de ofrecer esa materia y hora.

### Cambios manuales

Seleccionar una tarjeta y presionar **Asignar maestro**, o hacer doble clic sobre ella. Según el caso, estarán disponibles estas opciones:

- **Asignar:** usa un maestro que está libre a esa hora.
- **Intercambiar:** cambia de lugar a dos maestros. Ambas clases quedan fijas.
- **Reemplazar:** mueve un maestro a la clase elegida y deja pendiente la otra.
- **Quitar maestro:** deja la clase pendiente.

Las opciones nunca mueven a un maestro desde otra clase fija.

### Maestros y consultas

En **Gestionar maestros** se pueden crear o editar maestros y marcar las materias y horas que ofrece cada uno.

- Si se quita disponibilidad que está en uso, esas clases quedan pendientes. Presionar **Asignar automáticamente** para intentar cubrirlas.
- Si un maestro solo dejó de dar clases, usar **Dar de baja**.
- **Eliminar** es permanente: borra su disponibilidad y quita sus referencias de la bitácora.

El menú **Maestros** también incluye **Ver disponibilidad**, **Carga por maestro** y **Horario por maestro**. La bitácora está en **Registros → Ver bitácora** y muestra hasta los 3000 movimientos más recientes que cumplan los filtros.

## Reglas de asignación

Toda asignación debe cumplir dos reglas:

1. El maestro ofrece esa materia a esa hora en ese periodo.
2. El maestro no está en dos grupos a la misma hora.

La asignación automática considera solo maestros activos. Usa el **algoritmo de Kuhn** (emparejamiento bipartito) en cada hora para cubrir la mayor cantidad posible de clases pendientes, sin mover las asignaciones que el modo elegido debe conservar. Al probar candidatos, da preferencia en este orden:

1. El maestro que ya tenía la clase.
2. El que puede cubrir menos clases pendientes.
3. El que tiene menos carga.
4. La clave del maestro, como desempate.

Estas preferencias definen el orden de búsqueda; no garantizan el menor número posible de cambios ni una carga equilibrada.

## Pruebas

El proyecto incluye pruebas de consola para el algoritmo y los cambios manuales. No necesitan SQL Server. Desde la carpeta principal, ejecutar:

```bash
dotnet run --project AsignacionMaestros/tests/AsignacionMaestros.Pruebas
```

Cada prueba muestra `PASS` o `FAIL`. Si todas pasan, al final aparece `TODO BIEN`. Estas pruebas no cubren la interfaz ni la base de datos.

## Estructura del proyecto

```text
.
├── 1_EsquemaProyectoFinalBD.sql ... 6_VistaHorarioMaestro.sql
├── README.md
└── AsignacionMaestros/
    ├── AsignacionMaestros.sln
    ├── sql/                              Otra versión de los scripts
    ├── src/
    │   ├── AsignacionMaestros.Core/      Algoritmo y reglas
    │   └── AsignacionMaestros.Forms/     Interfaz
    │       └── Datos/                    Configuración y acceso a datos
    └── tests/
        └── AsignacionMaestros.Pruebas/   Pruebas de consola
```

## Problemas comunes

| Problema | Qué revisar |
|---|---|
| **No se pudo conectar a la base de datos** | Que SQL Server esté iniciado, que `Server` sea correcto, que el usuario tenga acceso y que se hayan ejecutado los scripts. El detalle del mensaje indica la causa |
| **No se pudo cargar el horario** | Que se haya ejecutado `6_VistaHorarioMaestro.sql` |
| SQL indica que un objeto o registro ya existe | Que no se estén repitiendo los scripts 1, 2 o 3 sobre una base que ya los tiene |
| Visual Studio no puede abrir o compilar la interfaz | La versión de Visual Studio, la carga de trabajo de escritorio y el SDK de .NET 8 |

## Limitaciones conocidas

- Se maneja un solo horario por periodo; la aplicación no distingue entre días.
- Los periodos, materias, grupos y horarios de grupos se cargan con SQL; no hay pantallas para crearlos.
- No hay un límite configurable de clases por maestro.
- Al dar de baja a un maestro, sus clases se liberan en **todos los periodos**, aunque el mensaje de confirmación menciona solo el actual.
- Cambiar directamente de un maestro a otro genera dos movimientos en la bitácora: uno al quitar al anterior y otro al asignar al nuevo.
- Al quitar disponibilidad, la reasignación no es automática.

## Créditos

Proyecto de Taller de Base de Datos, grupo SC5A. Los integrantes del equipo aparecen en la sección **Créditos** de la aplicación.
