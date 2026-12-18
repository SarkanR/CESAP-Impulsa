IF DB_NAME() <> N'BDCESAPIMPULSA'
BEGIN
    PRINT N'Seleccione BDCESAPIMPULSA antes de ejecutar el script.';
    SET NOEXEC ON;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Usuario_Obtener
    @Correo NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Nombre, Correo, ClaveHash, Rol
    FROM dbo.Usuarios
    WHERE Correo = @Correo AND Activo = 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Area_Listar
    @IncluirInactivas BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Nombre, Activo
    FROM dbo.Areas
    WHERE @IncluirInactivas = 1 OR Activo = 1
    ORDER BY Nombre;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Area_Guardar
    @Id INT,
    @Nombre NVARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;
    IF LEN(TRIM(@Nombre)) = 0
        THROW 51001, N'Ingrese el nombre del área.', 1;

    IF @Id = 0
    BEGIN
        INSERT INTO dbo.Areas (Nombre) VALUES (TRIM(@Nombre));
        SELECT CONVERT(INT, SCOPE_IDENTITY()) AS Id;
    END
    ELSE
    BEGIN
        UPDATE dbo.Areas SET Nombre = TRIM(@Nombre) WHERE Id = @Id;
        IF @@ROWCOUNT = 0 THROW 51004, N'El área no existe.', 1;
        SELECT @Id AS Id;
    END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Area_Desactivar
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Areas WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
            THROW 51004, N'El área no existe.', 1;

        IF EXISTS (SELECT 1 FROM dbo.Talleres WHERE AreaId = @Id AND Activo = 1)
            THROW 51001, N'Desactive primero los talleres del área.', 1;

        UPDATE dbo.Areas SET Activo = 0 WHERE Id = @Id;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Taller_Listar
    @Id INT = NULL,
    @AreaId INT = NULL,
    @Buscar NVARCHAR(120) = NULL,
    @IncluirHistorico BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.Id, t.AreaId, a.Nombre AS Area, t.Titulo, t.Descripcion,
           t.Especialista, t.InicioUtc, t.DuracionMin, t.Precio,
           t.CupoTotal, t.CupoDisponible, t.Activo, a.Activo AS AreaActiva
    FROM dbo.Talleres t
    INNER JOIN dbo.Areas a ON a.Id = t.AreaId
    WHERE (@Id IS NULL OR t.Id = @Id)
      AND (@AreaId IS NULL OR t.AreaId = @AreaId)
      AND (@Buscar IS NULL OR t.Titulo LIKE N'%' + @Buscar + N'%'
           OR t.Especialista LIKE N'%' + @Buscar + N'%')
      AND (@IncluirHistorico = 1 OR
          (t.Activo = 1 AND a.Activo = 1 AND t.InicioUtc > SYSUTCDATETIME()))
    ORDER BY t.InicioUtc, t.Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Taller_Guardar
    @Id INT,
    @AreaId INT,
    @Titulo NVARCHAR(120),
    @Descripcion NVARCHAR(350),
    @Especialista NVARCHAR(100),
    @InicioUtc DATETIME2(0),
    @DuracionMin INT,
    @Precio DECIMAL(10,2),
    @CupoTotal INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @DuracionMin NOT BETWEEN 30 AND 240 OR @Precio NOT BETWEEN 0 AND 10000
       OR @CupoTotal NOT BETWEEN 1 AND 100 OR LEN(TRIM(@Titulo)) = 0
       OR LEN(TRIM(@Descripcion)) = 0 OR LEN(TRIM(@Especialista)) = 0
        THROW 51001, N'Revise los datos del taller.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Areas WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @AreaId AND Activo = 1)
            THROW 51001, N'El área seleccionada no está disponible.', 1;

        IF @Id = 0
        BEGIN
            IF @InicioUtc <= SYSUTCDATETIME()
                THROW 51001, N'La fecha debe ser posterior a la actual.', 1;

            INSERT INTO dbo.Talleres
                (AreaId, Titulo, Descripcion, Especialista, InicioUtc,
                 DuracionMin, Precio, CupoTotal, CupoDisponible)
            VALUES
                (@AreaId, TRIM(@Titulo), TRIM(@Descripcion), TRIM(@Especialista),
                 @InicioUtc, @DuracionMin, @Precio, @CupoTotal, @CupoTotal);

            SET @Id = CONVERT(INT, SCOPE_IDENTITY());
        END
        ELSE
        BEGIN
            DECLARE @Ocupados INT;
            DECLARE @InicioAnterior DATETIME2(0);
            DECLARE @DuracionAnterior INT;

            SELECT @Ocupados = CupoTotal - CupoDisponible,
                   @InicioAnterior = InicioUtc,
                   @DuracionAnterior = DuracionMin
            FROM dbo.Talleres WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id;

            IF @Ocupados IS NULL
                THROW 51004, N'El taller no existe.', 1;

            IF @CupoTotal < @Ocupados
                THROW 51001, N'El aforo es menor que las reservas existentes.', 1;

            IF @Ocupados > 0 AND
               (@InicioUtc <> @InicioAnterior OR @DuracionMin <> @DuracionAnterior)
                THROW 51001, N'El taller tiene reservas. Mantenga su horario.', 1;

            IF @InicioUtc <> @InicioAnterior AND @InicioUtc <= SYSUTCDATETIME()
                THROW 51001, N'La nueva fecha debe ser posterior a la actual.', 1;

            UPDATE dbo.Talleres
            SET AreaId = @AreaId, Titulo = TRIM(@Titulo),
                Descripcion = TRIM(@Descripcion), Especialista = TRIM(@Especialista),
                InicioUtc = @InicioUtc, DuracionMin = @DuracionMin, Precio = @Precio,
                CupoTotal = @CupoTotal, CupoDisponible = @CupoTotal - @Ocupados
            WHERE Id = @Id;
        END;

        COMMIT TRANSACTION;
        SELECT @Id AS Id;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Taller_Desactivar
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Talleres WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
            THROW 51004, N'El taller no existe.', 1;

        IF EXISTS (SELECT 1 FROM dbo.OrdenDetalles d
                   INNER JOIN dbo.Talleres t ON t.Id = d.TallerId
                   WHERE d.TallerId = @Id AND d.Activa = 1
                     AND DATEADD(MINUTE, t.DuracionMin, t.InicioUtc) > SYSUTCDATETIME())
            THROW 51001, N'El taller tiene reservas pendientes de atención.', 1;

        UPDATE dbo.Talleres SET Activo = 0 WHERE Id = @Id;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Listar
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.Id, t.AreaId, a.Nombre AS Area, t.Titulo, t.Descripcion,
           t.Especialista, t.InicioUtc, t.DuracionMin, t.Precio,
           t.CupoTotal, t.CupoDisponible, t.Activo, a.Activo AS AreaActiva
    FROM dbo.Carrito c
    INNER JOIN dbo.Talleres t ON t.Id = c.TallerId
    INNER JOIN dbo.Areas a ON a.Id = t.AreaId
    WHERE c.UsuarioId = @UsuarioId
    ORDER BY t.InicioUtc, t.Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Agregar
    @UsuarioId INT,
    @TallerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @UsuarioId AND Rol = 'Alumno' AND Activo = 1)
            THROW 51004, N'La cuenta no está disponible.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Talleres t
                       INNER JOIN dbo.Areas a ON a.Id = t.AreaId
                       WHERE t.Id = @TallerId AND t.Activo = 1 AND a.Activo = 1
                         AND t.CupoDisponible > 0 AND t.InicioUtc > SYSUTCDATETIME())
            THROW 51001, N'El taller ya no tiene disponibilidad.', 1;

        IF EXISTS (SELECT 1 FROM dbo.OrdenDetalles
                   WHERE UsuarioId = @UsuarioId AND TallerId = @TallerId AND Activa = 1)
            THROW 51001, N'Ya tiene una reserva para este taller.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Carrito
                       WHERE UsuarioId = @UsuarioId AND TallerId = @TallerId)
        BEGIN
            IF (SELECT COUNT(*) FROM dbo.Carrito WHERE UsuarioId = @UsuarioId) >= 10
                THROW 51001, N'El carrito admite hasta diez talleres.', 1;

            INSERT INTO dbo.Carrito (UsuarioId, TallerId) VALUES (@UsuarioId, @TallerId);
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Quitar
    @UsuarioId INT,
    @TallerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @UsuarioId AND Activo = 1 AND Rol = 'Alumno')
            THROW 51004, N'La cuenta no está disponible.', 1;

        DELETE FROM dbo.Carrito WHERE UsuarioId = @UsuarioId AND TallerId = @TallerId;
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Orden_Confirmar
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Seleccion TABLE
    (
        TallerId INT PRIMARY KEY,
        Titulo NVARCHAR(120),
        Precio DECIMAL(10,2),
        InicioUtc DATETIME2(0),
        DuracionMin INT
    );
    DECLARE @Cantidad INT;
    DECLARE @OrdenId INT;
    DECLARE @Total DECIMAL(12,2);

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @UsuarioId AND Rol = 'Alumno' AND Activo = 1)
            THROW 51004, N'La cuenta no está disponible.', 1;

        SELECT @Cantidad = COUNT(*) FROM dbo.Carrito WHERE UsuarioId = @UsuarioId;
        IF @Cantidad = 0
            THROW 51001, N'El carrito está vacío.', 1;

        INSERT INTO @Seleccion (TallerId, Titulo, Precio, InicioUtc, DuracionMin)
        SELECT t.Id, t.Titulo, t.Precio, t.InicioUtc, t.DuracionMin
        FROM dbo.Carrito c
        INNER JOIN dbo.Talleres t WITH (UPDLOCK, HOLDLOCK) ON t.Id = c.TallerId
        INNER JOIN dbo.Areas a ON a.Id = t.AreaId
        WHERE c.UsuarioId = @UsuarioId AND t.Activo = 1 AND a.Activo = 1
          AND t.CupoDisponible > 0 AND t.InicioUtc > SYSUTCDATETIME();

        IF (SELECT COUNT(*) FROM @Seleccion) <> @Cantidad
            THROW 51001, N'Algún taller perdió disponibilidad. Revise el carrito.', 1;

        IF EXISTS (SELECT 1 FROM @Seleccion s
                   INNER JOIN dbo.OrdenDetalles d
                     ON d.TallerId = s.TallerId AND d.UsuarioId = @UsuarioId AND d.Activa = 1)
            THROW 51001, N'Ya tiene una reserva en un taller seleccionado.', 1;

        IF EXISTS (SELECT 1 FROM @Seleccion a
                   INNER JOIN @Seleccion b ON a.TallerId < b.TallerId
                   WHERE a.InicioUtc < DATEADD(MINUTE, b.DuracionMin, b.InicioUtc)
                     AND b.InicioUtc < DATEADD(MINUTE, a.DuracionMin, a.InicioUtc))
            THROW 51002, N'Dos talleres del carrito tienen horarios que se cruzan.', 1;

        IF EXISTS (SELECT 1 FROM @Seleccion s
                   INNER JOIN dbo.OrdenDetalles d ON d.UsuarioId = @UsuarioId AND d.Activa = 1
                   INNER JOIN dbo.Talleres t ON t.Id = d.TallerId
                   WHERE s.InicioUtc < DATEADD(MINUTE, t.DuracionMin, t.InicioUtc)
                     AND t.InicioUtc < DATEADD(MINUTE, s.DuracionMin, s.InicioUtc))
            THROW 51002, N'Un taller se cruza con una reserva de su agenda.', 1;

        SELECT @Total = SUM(Precio) FROM @Seleccion;

        INSERT INTO dbo.Ordenes (UsuarioId, Total, Estado, MetodoPago)
        VALUES (@UsuarioId, @Total, 'Confirmada', 'Demostracion');

        SET @OrdenId = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.OrdenDetalles (OrdenId, UsuarioId, TallerId, Titulo, Precio)
        SELECT @OrdenId, @UsuarioId, TallerId, Titulo, Precio FROM @Seleccion;

        UPDATE t
        SET CupoDisponible = t.CupoDisponible - 1
        FROM dbo.Talleres t
        INNER JOIN @Seleccion s ON s.TallerId = t.Id;

        DELETE FROM dbo.Carrito WHERE UsuarioId = @UsuarioId;

        COMMIT TRANSACTION;
        SELECT @OrdenId AS OrdenId, @Total AS Total;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Orden_ListarUsuario
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT o.Id AS OrdenId, o.FechaUtc, o.Total, o.Estado, d.Id AS DetalleId,
           d.TallerId, d.Titulo, a.Nombre AS Area, t.InicioUtc, t.DuracionMin,
           d.Precio, d.Asistencia, d.Activa
    FROM dbo.Ordenes o
    INNER JOIN dbo.OrdenDetalles d ON d.OrdenId = o.Id
    INNER JOIN dbo.Talleres t ON t.Id = d.TallerId
    INNER JOIN dbo.Areas a ON a.Id = t.AreaId
    WHERE o.UsuarioId = @UsuarioId
    ORDER BY o.Id DESC, t.InicioUtc, d.Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Orden_Cancelar
    @UsuarioId INT,
    @OrdenId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
                       WHERE Id = @UsuarioId AND Rol = 'Alumno' AND Activo = 1)
            THROW 51004, N'La cuenta no está disponible.', 1;

        DECLARE @Estado VARCHAR(15);
        SELECT @Estado = Estado
        FROM dbo.Ordenes WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @OrdenId AND UsuarioId = @UsuarioId;

        IF @Estado IS NULL
            THROW 51004, N'La reserva no existe.', 1;

        IF @Estado <> 'Confirmada'
            THROW 51001, N'La reserva ya fue cancelada.', 1;

        IF EXISTS (SELECT 1 FROM dbo.OrdenDetalles d
                   INNER JOIN dbo.Talleres t ON t.Id = d.TallerId
                   WHERE d.OrdenId = @OrdenId
                     AND (d.Asistencia = 1 OR t.InicioUtc <= SYSUTCDATETIME()))
            THROW 51001, N'La cancelación debe hacerse antes de iniciar todos los talleres.', 1;

        UPDATE t SET CupoDisponible = CupoDisponible + 1
        FROM dbo.Talleres t
        INNER JOIN dbo.OrdenDetalles d ON d.TallerId = t.Id
        WHERE d.OrdenId = @OrdenId AND d.Activa = 1;

        UPDATE dbo.OrdenDetalles SET Activa = 0 WHERE OrdenId = @OrdenId;
        UPDATE dbo.Ordenes SET Estado = 'Cancelada' WHERE Id = @OrdenId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Orden_MarcarAsistencia
    @DetalleId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE d SET Asistencia = 1
    FROM dbo.OrdenDetalles d
    INNER JOIN dbo.Talleres t ON t.Id = d.TallerId
    WHERE d.Id = @DetalleId AND d.Activa = 1
      AND t.InicioUtc <= SYSUTCDATETIME();

    IF @@ROWCOUNT = 0
        THROW 51001, N'La reserva debe estar activa y el taller debe haber iniciado.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Reporte_Reservas
    @DesdeUtc DATETIME2(0) = NULL,
    @HastaExclusivoUtc DATETIME2(0) = NULL,
    @AreaId INT = NULL,
    @Estado VARCHAR(15) = NULL,
    @Pagina INT = 1,
    @Tamano INT = 6
AS
BEGIN
    SET NOCOUNT ON;

    SELECT o.Id AS OrdenId, o.FechaUtc, o.Estado, u.Nombre AS Alumno,
           d.Id AS DetalleId, d.Titulo, a.Nombre AS Area,
           t.InicioUtc, d.Precio, d.Asistencia
    INTO #Filtradas
    FROM dbo.Ordenes o
    INNER JOIN dbo.Usuarios u ON u.Id = o.UsuarioId
    INNER JOIN dbo.OrdenDetalles d ON d.OrdenId = o.Id
    INNER JOIN dbo.Talleres t ON t.Id = d.TallerId
    INNER JOIN dbo.Areas a ON a.Id = t.AreaId
    WHERE (@DesdeUtc IS NULL OR o.FechaUtc >= @DesdeUtc)
      AND (@HastaExclusivoUtc IS NULL OR o.FechaUtc < @HastaExclusivoUtc)
      AND (@AreaId IS NULL OR t.AreaId = @AreaId)
      AND (@Estado IS NULL OR o.Estado = @Estado);

    DECLARE @Total INT = (SELECT COUNT(*) FROM #Filtradas);
    IF @Tamano NOT BETWEEN 1 AND 50 SET @Tamano = 6;
    DECLARE @Paginas INT = CASE WHEN @Total = 0 THEN 1 ELSE (@Total + @Tamano - 1) / @Tamano END;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @Pagina > @Paginas SET @Pagina = @Paginas;

    SELECT @Total AS TotalRegistros, @Pagina AS Pagina, @Paginas AS TotalPaginas,
           COALESCE(SUM(CASE WHEN Estado = 'Confirmada' THEN Precio ELSE 0 END), 0) AS ImporteConfirmado,
           COALESCE(SUM(CASE WHEN Estado = 'Confirmada' THEN 1 ELSE 0 END), 0) AS CuposConfirmados,
           COALESCE(SUM(CASE WHEN Asistencia = 1 THEN 1 ELSE 0 END), 0) AS Asistencias
    FROM #Filtradas;

    SELECT OrdenId, FechaUtc, Estado, Alumno, DetalleId, Titulo, Area,
           InicioUtc, Precio, Asistencia
    FROM #Filtradas
    ORDER BY FechaUtc DESC, DetalleId DESC
    OFFSET (@Pagina - 1) * @Tamano ROWS FETCH NEXT @Tamano ROWS ONLY;
END;
GO

SET NOEXEC OFF;
GO
