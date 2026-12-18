IF DB_NAME() <> N'BDCESAPIMPULSA'
    THROW 51000, N'Seleccione BDCESAPIMPULSA antes de cargar los datos.', 1;

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF EXISTS (SELECT 1 FROM dbo.Usuarios)
   OR EXISTS (SELECT 1 FROM dbo.Areas)
   OR EXISTS (SELECT 1 FROM dbo.Talleres)
   OR EXISTS (SELECT 1 FROM dbo.Ordenes)
BEGIN
    PRINT N'La base ya contiene datos. Se conserva la información existente.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT INTO dbo.Usuarios (Nombre, Correo, ClaveHash, Rol)
    VALUES
        (N'Equipo académico', N'admin@demo.cesap.local', N'AQAAAAIAAYagAAAAEDzGYsXD1xvAUQhbK+GyU7nuyqAE+CKMmN2sUsuKnc4Huiaa6Q5czxSnyCQPLzcPWg==', 'Administrador'),
        (N'Andrea Quispe', N'alumno@demo.cesap.local', N'AQAAAAIAAYagAAAAEPCDhaVOgHJu+A3UnWZAc2vqkQSWP+vAesPEtqMn5aJWexmk6jwiJsK13Y6X74nBrQ==', 'Alumno'),
        (N'Luis Rojas', N'alumno2@demo.cesap.local', N'AQAAAAIAAYagAAAAEPql17LOFupdHTpN/J4InCGYMGe2oisqIPbmZGO/wos/+TSlMhVD0H2x54iqybQSHg==', 'Alumno'),
        (N'Camila Vega', N'alumno3@demo.cesap.local', N'AQAAAAIAAYagAAAAEIc3O0qVu2x4Ze77PO4xNJ8PpYpHOfFdPejRGqxBIteK7p8PQiBaLDo2oDk1DLKtow==', 'Alumno');

    INSERT INTO dbo.Areas (Nombre)
    VALUES (N'Educación'), (N'Psicología'), (N'Derecho'),
           (N'Empresarial'), (N'Salud');

    DECLARE @Edu INT = (SELECT Id FROM dbo.Areas WHERE Nombre = N'Educación');
    DECLARE @Psi INT = (SELECT Id FROM dbo.Areas WHERE Nombre = N'Psicología');
    DECLARE @Der INT = (SELECT Id FROM dbo.Areas WHERE Nombre = N'Derecho');
    DECLARE @Emp INT = (SELECT Id FROM dbo.Areas WHERE Nombre = N'Empresarial');
    DECLARE @Sal INT = (SELECT Id FROM dbo.Areas WHERE Nombre = N'Salud');
    DECLARE @Base DATETIME2(0) = DATEADD(HOUR, 23, CONVERT(DATETIME2(0), CONVERT(DATE, SYSUTCDATETIME())));

    INSERT INTO dbo.Talleres
        (AreaId, Titulo, Descripcion, Especialista, InicioUtc, DuracionMin, Precio, CupoTotal, CupoDisponible, Activo)
    VALUES
        (@Emp, N'Excel para gestión de indicadores', N'Construye un tablero de seguimiento con datos de ejemplo y fórmulas de uso diario.', N'Equipo empresarial', DATEADD(DAY, 1, @Base), 90, 39.00, 12, 12, 1),
        (@Edu, N'Rúbricas por competencias', N'Diseña criterios y niveles de logro para una actividad de evaluación formativa.', N'Equipo de educación', DATEADD(DAY, 2, @Base), 90, 35.00, 12, 12, 1),
        (@Psi, N'Entrevista y escucha activa', N'Practica técnicas de comunicación mediante situaciones guiadas y retroalimentación.', N'Equipo de psicología', DATEADD(DAY, 3, @Base), 90, 45.00, 10, 10, 1),
        (@Der, N'Clínica de redacción jurídica', N'Organiza un escrito a partir de un caso ficticio y revisa su claridad.', N'Equipo de derecho', DATEADD(DAY, 4, @Base), 120, 45.00, 15, 15, 1),
        (@Sal, N'Lectura crítica de casos', N'Revisa la estructura de un caso académico y organiza preguntas para el análisis.', N'Equipo de salud', DATEADD(DAY, 5, @Base), 120, 49.00, 8, 8, 1),
        (@Emp, N'Power BI para servicios', N'Explora indicadores de atención y crea un reporte con un conjunto de datos de práctica.', N'Equipo empresarial', DATEADD(DAY, 6, @Base), 90, 49.00, 10, 10, 1),
        (@Edu, N'Evaluación formativa digital', N'Prepara una actividad breve de evaluación con recursos digitales y criterios de revisión.', N'Equipo de educación', DATEADD(DAY, 7, @Base), 60, 29.00, 1, 1, 1),
        (@Psi, N'Comunicación empática', N'Aplica estrategias de comunicación en un ejercicio de acompañamiento profesional.', N'Equipo de psicología', DATEADD(DAY, 8, @Base), 60, 29.00, 6, 6, 1),
        (@Edu, N'Clase demostrativa y retroalimentación', N'Actividad de práctica ya realizada para el historial del participante.', N'Equipo de educación', DATEADD(DAY, -3, @Base), 90, 35.00, 10, 10, 0);

    DECLARE @Alumno INT = (SELECT Id FROM dbo.Usuarios WHERE Correo = N'alumno@demo.cesap.local');
    DECLARE @Alumno2 INT = (SELECT Id FROM dbo.Usuarios WHERE Correo = N'alumno2@demo.cesap.local');
    DECLARE @Alumno3 INT = (SELECT Id FROM dbo.Usuarios WHERE Correo = N'alumno3@demo.cesap.local');
    DECLARE @Orden INT;
    DECLARE @Total DECIMAL(12,2);

    SELECT @Total = Precio FROM dbo.Talleres WHERE Titulo = N'Clase demostrativa y retroalimentación';
    INSERT INTO dbo.Ordenes (UsuarioId, FechaUtc, Total, Estado, MetodoPago)
    VALUES (@Alumno, DATEADD(DAY, -10, @Base), @Total, 'Confirmada', 'Demostracion');
    SET @Orden = CONVERT(INT, SCOPE_IDENTITY());
    INSERT INTO dbo.OrdenDetalles (OrdenId, UsuarioId, TallerId, Titulo, Precio, Asistencia)
    SELECT @Orden, @Alumno, Id, Titulo, Precio, 1
    FROM dbo.Talleres WHERE Titulo = N'Clase demostrativa y retroalimentación';

    SELECT @Total = SUM(Precio) FROM dbo.Talleres
    WHERE Titulo IN (N'Excel para gestión de indicadores', N'Rúbricas por competencias',
                     N'Entrevista y escucha activa', N'Clínica de redacción jurídica');
    INSERT INTO dbo.Ordenes (UsuarioId, FechaUtc, Total, Estado, MetodoPago)
    VALUES (@Alumno2, DATEADD(DAY, -2, @Base), @Total, 'Confirmada', 'Demostracion');
    SET @Orden = CONVERT(INT, SCOPE_IDENTITY());
    INSERT INTO dbo.OrdenDetalles (OrdenId, UsuarioId, TallerId, Titulo, Precio)
    SELECT @Orden, @Alumno2, Id, Titulo, Precio FROM dbo.Talleres
    WHERE Titulo IN (N'Excel para gestión de indicadores', N'Rúbricas por competencias',
                     N'Entrevista y escucha activa', N'Clínica de redacción jurídica');

    SELECT @Total = SUM(Precio) FROM dbo.Talleres
    WHERE Titulo IN (N'Lectura crítica de casos', N'Power BI para servicios', N'Comunicación empática');
    INSERT INTO dbo.Ordenes (UsuarioId, FechaUtc, Total, Estado, MetodoPago)
    VALUES (@Alumno3, DATEADD(DAY, -1, @Base), @Total, 'Confirmada', 'Demostracion');
    SET @Orden = CONVERT(INT, SCOPE_IDENTITY());
    INSERT INTO dbo.OrdenDetalles (OrdenId, UsuarioId, TallerId, Titulo, Precio)
    SELECT @Orden, @Alumno3, Id, Titulo, Precio FROM dbo.Talleres
    WHERE Titulo IN (N'Lectura crítica de casos', N'Power BI para servicios', N'Comunicación empática');

    SELECT @Total = Precio FROM dbo.Talleres WHERE Titulo = N'Power BI para servicios';
    INSERT INTO dbo.Ordenes (UsuarioId, FechaUtc, Total, Estado, MetodoPago)
    VALUES (@Alumno2, DATEADD(DAY, -3, @Base), @Total, 'Cancelada', 'Demostracion');
    SET @Orden = CONVERT(INT, SCOPE_IDENTITY());
    INSERT INTO dbo.OrdenDetalles (OrdenId, UsuarioId, TallerId, Titulo, Precio, Activa)
    SELECT @Orden, @Alumno2, Id, Titulo, Precio, 0
    FROM dbo.Talleres WHERE Titulo = N'Power BI para servicios';

    UPDATE t
    SET CupoDisponible = CupoTotal -
        (SELECT COUNT(*) FROM dbo.OrdenDetalles d WHERE d.TallerId = t.Id AND d.Activa = 1)
    FROM dbo.Talleres t;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT COUNT(*) AS Talleres FROM dbo.Talleres;
SELECT COUNT(*) AS Ordenes FROM dbo.Ordenes;
GO
