IF DB_NAME() <> N'BDCESAPIMPULSA'
    THROW 52000, N'Seleccione BDCESAPIMPULSA.', 1;

SET NOCOUNT ON;

IF EXISTS
(
    SELECT 1
    FROM dbo.Talleres t
    WHERE t.CupoDisponible <> t.CupoTotal -
        (SELECT COUNT(*) FROM dbo.OrdenDetalles d WHERE d.TallerId = t.Id AND d.Activa = 1)
       OR t.CupoDisponible < 0 OR t.CupoDisponible > t.CupoTotal
)
    THROW 52001, N'Error de integridad en el aforo.', 1;

SELECT N'BD-01' AS Prueba, N'Aforo coincide con las reservas activas' AS Verificacion, N'Aprobada' AS Resultado;

IF EXISTS
(
    SELECT 1 FROM dbo.Ordenes o
    WHERE o.Total <> COALESCE((SELECT SUM(d.Precio) FROM dbo.OrdenDetalles d WHERE d.OrdenId = o.Id), 0)
       OR NOT EXISTS (SELECT 1 FROM dbo.OrdenDetalles d WHERE d.OrdenId = o.Id)
)
    THROW 52002, N'El total de una orden no coincide con sus detalles.', 1;

SELECT N'BD-02' AS Prueba, N'Total de cada orden igual a la suma de detalles' AS Verificacion, N'Aprobada' AS Resultado;

IF EXISTS
(
    SELECT UsuarioId, TallerId FROM dbo.OrdenDetalles
    WHERE Activa = 1 GROUP BY UsuarioId, TallerId HAVING COUNT(*) > 1
)
    THROW 52003, N'Existen reservas activas duplicadas.', 1;

SELECT N'BD-03' AS Prueba, N'Una reserva activa por alumno y taller' AS Verificacion, N'Aprobada' AS Resultado;

IF EXISTS
(
    SELECT 1 FROM dbo.Ordenes o
    INNER JOIN dbo.OrdenDetalles d ON d.OrdenId = o.Id
    WHERE (o.Estado = 'Cancelada' AND d.Activa = 1)
       OR (o.Estado = 'Confirmada' AND d.Activa = 0)
       OR (d.Asistencia = 1 AND d.Activa = 0)
)
    THROW 52004, N'Hay una orden con estado inconsistente.', 1;

SELECT N'BD-04' AS Prueba, N'Estados de orden, detalle y asistencia consistentes' AS Verificacion, N'Aprobada' AS Resultado;

IF EXISTS
(
    SELECT 1
    FROM dbo.OrdenDetalles a
    INNER JOIN dbo.OrdenDetalles b ON b.UsuarioId = a.UsuarioId AND b.Id > a.Id
    INNER JOIN dbo.Talleres ta ON ta.Id = a.TallerId
    INNER JOIN dbo.Talleres tb ON tb.Id = b.TallerId
    WHERE a.Activa = 1 AND b.Activa = 1
      AND ta.InicioUtc < DATEADD(MINUTE, tb.DuracionMin, tb.InicioUtc)
      AND tb.InicioUtc < DATEADD(MINUTE, ta.DuracionMin, ta.InicioUtc)
)
    THROW 52005, N'Se detectó un cruce de horario en reservas activas.', 1;

SELECT N'BD-05' AS Prueba, N'Agenda sin horarios superpuestos' AS Verificacion, N'Aprobada' AS Resultado;

SELECT t.Id, t.Titulo, t.CupoTotal, t.CupoDisponible,
       (SELECT COUNT(*) FROM dbo.OrdenDetalles d WHERE d.TallerId = t.Id AND d.Activa = 1) AS ReservasActivas
FROM dbo.Talleres t
ORDER BY t.Id;
GO
