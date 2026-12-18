IF DB_NAME() <> N'BDCESAPIMPULSA'
BEGIN
    PRINT N'Seleccione BDCESAPIMPULSA antes de ejecutar el script.';
    SET NOEXEC ON;
END;
GO

IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios
    (
        Id INT IDENTITY(1,1) CONSTRAINT PK_Usuarios PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        Correo NVARCHAR(150) NOT NULL CONSTRAINT UQ_Usuarios_Correo UNIQUE,
        ClaveHash NVARCHAR(512) NOT NULL,
        Rol VARCHAR(20) NOT NULL CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Alumno','Administrador')),
        Activo BIT NOT NULL CONSTRAINT DF_Usuarios_Activo DEFAULT 1
    );
END;
GO

IF OBJECT_ID(N'dbo.Areas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Areas
    (
        Id INT IDENTITY(1,1) CONSTRAINT PK_Areas PRIMARY KEY,
        Nombre NVARCHAR(60) NOT NULL CONSTRAINT UQ_Areas_Nombre UNIQUE,
        Activo BIT NOT NULL CONSTRAINT DF_Areas_Activo DEFAULT 1
    );
END;
GO

IF OBJECT_ID(N'dbo.Talleres', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Talleres
    (
        Id INT IDENTITY(1,1) CONSTRAINT PK_Talleres PRIMARY KEY,
        AreaId INT NOT NULL CONSTRAINT FK_Talleres_Areas REFERENCES dbo.Areas(Id),
        Titulo NVARCHAR(120) NOT NULL,
        Descripcion NVARCHAR(350) NOT NULL,
        Especialista NVARCHAR(100) NOT NULL,
        InicioUtc DATETIME2(0) NOT NULL,
        DuracionMin INT NOT NULL CONSTRAINT CK_Talleres_Duracion CHECK (DuracionMin BETWEEN 30 AND 240),
        Precio DECIMAL(10,2) NOT NULL CONSTRAINT CK_Talleres_Precio CHECK (Precio BETWEEN 0 AND 10000),
        CupoTotal INT NOT NULL CONSTRAINT CK_Talleres_Cupo CHECK (CupoTotal BETWEEN 1 AND 100),
        CupoDisponible INT NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Talleres_Activo DEFAULT 1,
        CONSTRAINT CK_Talleres_Disponible CHECK (CupoDisponible BETWEEN 0 AND CupoTotal)
    );
    CREATE INDEX IX_Talleres_Area_Inicio ON dbo.Talleres(AreaId, InicioUtc);
END;
GO

IF OBJECT_ID(N'dbo.Carrito', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Carrito
    (
        UsuarioId INT NOT NULL CONSTRAINT FK_Carrito_Usuarios REFERENCES dbo.Usuarios(Id),
        TallerId INT NOT NULL CONSTRAINT FK_Carrito_Talleres REFERENCES dbo.Talleres(Id),
        FechaUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Carrito_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Carrito PRIMARY KEY (UsuarioId, TallerId)
    );
END;
GO

IF OBJECT_ID(N'dbo.Ordenes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Ordenes
    (
        Id INT IDENTITY(1,1) CONSTRAINT PK_Ordenes PRIMARY KEY,
        UsuarioId INT NOT NULL CONSTRAINT FK_Ordenes_Usuarios REFERENCES dbo.Usuarios(Id),
        FechaUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Ordenes_Fecha DEFAULT SYSUTCDATETIME(),
        Total DECIMAL(12,2) NOT NULL CONSTRAINT CK_Ordenes_Total CHECK (Total >= 0),
        Estado VARCHAR(15) NOT NULL CONSTRAINT CK_Ordenes_Estado CHECK (Estado IN ('Confirmada','Cancelada')),
        MetodoPago VARCHAR(20) NOT NULL CONSTRAINT CK_Ordenes_Metodo CHECK (MetodoPago = 'Demostracion'),
        CONSTRAINT UQ_Ordenes_IdUsuario UNIQUE (Id, UsuarioId)
    );
    CREATE INDEX IX_Ordenes_Usuario_Fecha ON dbo.Ordenes(UsuarioId, FechaUtc DESC);
    CREATE INDEX IX_Ordenes_Fecha_Estado ON dbo.Ordenes(FechaUtc, Estado);
END;
GO

IF OBJECT_ID(N'dbo.OrdenDetalles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrdenDetalles
    (
        Id INT IDENTITY(1,1) CONSTRAINT PK_OrdenDetalles PRIMARY KEY,
        OrdenId INT NOT NULL,
        UsuarioId INT NOT NULL,
        TallerId INT NOT NULL CONSTRAINT FK_Detalles_Talleres REFERENCES dbo.Talleres(Id),
        Titulo NVARCHAR(120) NOT NULL,
        Precio DECIMAL(10,2) NOT NULL CONSTRAINT CK_Detalles_Precio CHECK (Precio >= 0),
        Activa BIT NOT NULL CONSTRAINT DF_Detalles_Activa DEFAULT 1,
        Asistencia BIT NOT NULL CONSTRAINT DF_Detalles_Asistencia DEFAULT 0,
        CONSTRAINT FK_Detalles_OrdenUsuario FOREIGN KEY (OrdenId, UsuarioId)
            REFERENCES dbo.Ordenes(Id, UsuarioId),
        CONSTRAINT UQ_Detalles_OrdenTaller UNIQUE (OrdenId, TallerId),
        CONSTRAINT CK_Detalles_Asistencia CHECK (Asistencia = 0 OR Activa = 1)
    );
    CREATE UNIQUE INDEX UX_Detalles_ReservaActiva
        ON dbo.OrdenDetalles(UsuarioId, TallerId) WHERE Activa = 1;
    CREATE INDEX IX_Detalles_Taller_Activa ON dbo.OrdenDetalles(TallerId, Activa);
END;
GO

SET NOEXEC OFF;
GO
