USE master;
GO

IF DB_ID('BD_EventosTI_Final') IS NOT NULL
BEGIN
    ALTER DATABASE BD_EventosTI_Final SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE BD_EventosTI_Final;
END;
GO

CREATE DATABASE BD_EventosTI_Final;
GO

USE BD_EventosTI_Final;
GO

CREATE TABLE Eventos (
    IdEvento INT IDENTITY(1,1) PRIMARY KEY,
    TituloTema VARCHAR(200) NOT NULL,
    Expositor VARCHAR(150) NOT NULL,
    LugarModalidad VARCHAR(200) NOT NULL,
    FechaHora DATETIME2 NOT NULL,
    DuracionHoras INT NOT NULL CHECK (DuracionHoras > 0),
    CategoriaTI VARCHAR(100) NOT NULL,
    Capacidad INT NOT NULL CHECK (Capacidad > 0),
    Activo BIT NOT NULL DEFAULT 1
);

CREATE TABLE Participantes (
    IdParticipante INT IDENTITY(1,1) PRIMARY KEY,
    Dni CHAR(8) NOT NULL UNIQUE,
    Nombres VARCHAR(100) NOT NULL,
    Apellidos VARCHAR(100) NOT NULL,
    Correo VARCHAR(150) NOT NULL,
    Telefono VARCHAR(20) NOT NULL,
    EmpresaUniversidad VARCHAR(150) NOT NULL,
    CONSTRAINT CK_Participantes_Dni
        CHECK (Dni NOT LIKE '%[^0-9]%')
);

CREATE TABLE Inscripciones (
    IdInscripcion INT IDENTITY(1,1) PRIMARY KEY,
    IdEvento INT NOT NULL,
    IdParticipante INT NOT NULL,
    FechaRegistro DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Estado VARCHAR(20) NOT NULL DEFAULT 'Confirmada',
    CONSTRAINT FK_Inscripciones_Eventos
        FOREIGN KEY (IdEvento) REFERENCES Eventos(IdEvento),
    CONSTRAINT FK_Inscripciones_Participantes
        FOREIGN KEY (IdParticipante) REFERENCES Participantes(IdParticipante),
    CONSTRAINT UQ_Inscripciones
        UNIQUE (IdEvento, IdParticipante),
    CONSTRAINT CK_Inscripciones_Estado
        CHECK (Estado IN ('Confirmada', 'Cancelada'))
);

CREATE TABLE Usuarios (
    IdUsuario INT IDENTITY(1,1) PRIMARY KEY,
    NombreCompleto VARCHAR(150) NOT NULL,
    Correo VARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    Rol VARCHAR(20) NOT NULL DEFAULT 'Participante',
    Activo BIT NOT NULL DEFAULT 1,
    CONSTRAINT CK_Usuarios_Rol
        CHECK (Rol IN ('Administrador', 'Participante'))
);

CREATE INDEX IX_Inscripciones_Evento_Estado
ON Inscripciones(IdEvento, Estado);
GO

CREATE VIEW vw_Eventos
AS
SELECT
    E.IdEvento,
    E.TituloTema,
    E.Expositor,
    E.LugarModalidad,
    E.FechaHora,
    E.DuracionHoras,
    E.CategoriaTI,
    E.Capacidad,
    E.Activo,
    E.Capacidad - (
        SELECT COUNT(*)
        FROM Inscripciones I
        WHERE I.IdEvento = E.IdEvento
        AND I.Estado = 'Confirmada'
    ) AS Vacantes
FROM Eventos E;
GO

CREATE PROCEDURE sp_ListarEventos
    @Busqueda VARCHAR(200) = NULL,
    @SoloActivos BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM vw_Eventos
    WHERE (@SoloActivos = 0 OR Activo = 1)
    AND (
        @Busqueda IS NULL
        OR TituloTema LIKE '%' + @Busqueda + '%'
        OR Expositor LIKE '%' + @Busqueda + '%'
        OR CategoriaTI LIKE '%' + @Busqueda + '%'
    )
    ORDER BY FechaHora;
END;
GO

CREATE PROCEDURE sp_ObtenerEvento
    @IdEvento INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM vw_Eventos
    WHERE IdEvento = @IdEvento;
END;
GO

CREATE PROCEDURE sp_RegistrarEvento
    @TituloTema VARCHAR(200),
    @Expositor VARCHAR(150),
    @LugarModalidad VARCHAR(200),
    @FechaHora DATETIME2,
    @DuracionHoras INT,
    @CategoriaTI VARCHAR(100),
    @Capacidad INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @FechaHora <= SYSDATETIME()
        THROW 50001, 'La fecha del evento debe ser futura.', 1;

    INSERT INTO Eventos (
        TituloTema, Expositor, LugarModalidad,
        FechaHora, DuracionHoras, CategoriaTI, Capacidad
    )
    VALUES (
        @TituloTema, @Expositor, @LugarModalidad,
        @FechaHora, @DuracionHoras, @CategoriaTI, @Capacidad
    );

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdEvento;
END;
GO

CREATE PROCEDURE sp_ActualizarEvento
    @IdEvento INT,
    @TituloTema VARCHAR(200),
    @Expositor VARCHAR(150),
    @LugarModalidad VARCHAR(200),
    @FechaHora DATETIME2,
    @DuracionHoras INT,
    @CategoriaTI VARCHAR(100),
    @Capacidad INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1
        FROM Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE IdEvento = @IdEvento AND Activo = 1
    )
    BEGIN
        ROLLBACK;
        THROW 50002, 'El evento no existe o esta inactivo.', 1;
    END;

    IF @Capacidad < (
        SELECT COUNT(*)
        FROM Inscripciones
        WHERE IdEvento = @IdEvento
        AND Estado = 'Confirmada'
    )
    BEGIN
        ROLLBACK;
        THROW 50003, 'La capacidad no puede ser menor que los inscritos.', 1;
    END;

    UPDATE Eventos
    SET TituloTema = @TituloTema,
        Expositor = @Expositor,
        LugarModalidad = @LugarModalidad,
        FechaHora = @FechaHora,
        DuracionHoras = @DuracionHoras,
        CategoriaTI = @CategoriaTI,
        Capacidad = @Capacidad
    WHERE IdEvento = @IdEvento;

    COMMIT;
END;
GO

CREATE PROCEDURE sp_EliminarEvento
    @IdEvento INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1
        FROM Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE IdEvento = @IdEvento AND Activo = 1
    )
    BEGIN
        ROLLBACK;
        THROW 50004, 'El evento no existe o esta inactivo.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM Inscripciones
        WHERE IdEvento = @IdEvento
        AND Estado = 'Confirmada'
    )
    BEGIN
        ROLLBACK;
        THROW 50005, 'El evento tiene inscripciones confirmadas.', 1;
    END;

    UPDATE Eventos
    SET Activo = 0
    WHERE IdEvento = @IdEvento;

    COMMIT;
END;
GO

CREATE PROCEDURE sp_RegistrarInscripcion
    @IdEvento INT,
    @Dni CHAR(8),
    @Nombres VARCHAR(100),
    @Apellidos VARCHAR(100),
    @Correo VARCHAR(150),
    @Telefono VARCHAR(20),
    @EmpresaUniversidad VARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Capacidad INT;
        DECLARE @IdParticipante INT;
        DECLARE @IdInscripcion INT;
        DECLARE @Ocupadas INT;

        SELECT @Capacidad = Capacidad
        FROM Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE IdEvento = @IdEvento
        AND Activo = 1
        AND FechaHora > SYSDATETIME();

        IF @Capacidad IS NULL
            THROW 50006, 'El evento no esta disponible.', 1;

        SELECT @Ocupadas = COUNT(*)
        FROM Inscripciones
        WHERE IdEvento = @IdEvento
        AND Estado = 'Confirmada';

        IF @Ocupadas >= @Capacidad
            THROW 50007, 'No existen vacantes disponibles.', 1;

        SELECT @IdParticipante = IdParticipante
        FROM Participantes WITH (UPDLOCK, HOLDLOCK)
        WHERE Dni = @Dni;

        IF @IdParticipante IS NULL
        BEGIN
            INSERT INTO Participantes (
                Dni, Nombres, Apellidos, Correo,
                Telefono, EmpresaUniversidad
            )
            VALUES (
                @Dni, @Nombres, @Apellidos, @Correo,
                @Telefono, @EmpresaUniversidad
            );

            SET @IdParticipante = CAST(SCOPE_IDENTITY() AS INT);
        END;

        IF EXISTS (
            SELECT 1
            FROM Inscripciones
            WHERE IdEvento = @IdEvento
            AND IdParticipante = @IdParticipante
            AND Estado = 'Confirmada'
        )
            THROW 50008, 'El participante ya esta inscrito.', 1;

        SELECT @IdInscripcion = IdInscripcion
        FROM Inscripciones
        WHERE IdEvento = @IdEvento
        AND IdParticipante = @IdParticipante;

        IF @IdInscripcion IS NULL
        BEGIN
            INSERT INTO Inscripciones (
                IdEvento, IdParticipante
            )
            VALUES (
                @IdEvento, @IdParticipante
            );

            SET @IdInscripcion = CAST(SCOPE_IDENTITY() AS INT);
        END
        ELSE
        BEGIN
            UPDATE Inscripciones
            SET Estado = 'Confirmada',
                FechaRegistro = SYSDATETIME()
            WHERE IdInscripcion = @IdInscripcion;
        END;

        COMMIT;

        SELECT
            @IdInscripcion AS IdInscripcion,
            'Inscripcion registrada correctamente.' AS Mensaje;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH;
END;
GO

CREATE PROCEDURE sp_CancelarInscripcion
    @IdInscripcion INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @IdEvento INT;
    DECLARE @Capacidad INT;

    SELECT @IdEvento = IdEvento
    FROM Inscripciones
    WHERE IdInscripcion = @IdInscripcion;

    SELECT @Capacidad = Capacidad
    FROM Eventos WITH (UPDLOCK, HOLDLOCK)
    WHERE IdEvento = @IdEvento;

    UPDATE Inscripciones
    SET Estado = 'Cancelada'
    WHERE IdInscripcion = @IdInscripcion
    AND Estado = 'Confirmada';

    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50009, 'No existe una inscripcion confirmada.', 1;
    END;

    COMMIT;
END;
GO

CREATE PROCEDURE sp_ListarParticipantes
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM Participantes
    ORDER BY Apellidos, Nombres;
END;
GO

CREATE PROCEDURE sp_ReporteInscripciones
    @IdEvento INT = NULL,
    @Busqueda VARCHAR(150) = NULL,
    @Estado VARCHAR(20) = NULL,
    @Pagina INT = 1,
    @Cantidad INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    IF @Pagina < 1 OR @Cantidad < 1 OR @Cantidad > 100
        THROW 50010, 'Parametros de paginacion invalidos.', 1;

    SELECT
        I.IdInscripcion,
        I.IdEvento,
        E.TituloTema,
        P.Dni,
        P.Nombres,
        P.Apellidos,
        P.Correo,
        P.Telefono,
        P.EmpresaUniversidad,
        I.FechaRegistro,
        I.Estado
    INTO #Resultados
    FROM Inscripciones I
    INNER JOIN Eventos E
        ON I.IdEvento = E.IdEvento
    INNER JOIN Participantes P
        ON I.IdParticipante = P.IdParticipante
    WHERE (@IdEvento IS NULL OR I.IdEvento = @IdEvento)
    AND (@Estado IS NULL OR I.Estado = @Estado)
    AND (
        @Busqueda IS NULL
        OR P.Dni LIKE '%' + @Busqueda + '%'
        OR CONCAT(P.Nombres, ' ', P.Apellidos)
            LIKE '%' + @Busqueda + '%'
    );

    SELECT COUNT(*) AS TotalRegistros
    FROM #Resultados;

    SELECT *
    FROM #Resultados
    ORDER BY FechaRegistro DESC, IdInscripcion DESC
    OFFSET (CAST(@Pagina AS BIGINT) - 1) * @Cantidad ROWS
    FETCH NEXT @Cantidad ROWS ONLY;
END;
GO

CREATE PROCEDURE sp_ObtenerUsuarioPorCorreo
    @Correo VARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM Usuarios
    WHERE Correo = @Correo
    AND Activo = 1;
END;
GO

CREATE PROCEDURE sp_RegistrarUsuario
    @NombreCompleto VARCHAR(150),
    @Correo VARCHAR(150),
    @PasswordHash NVARCHAR(500),
    @Rol VARCHAR(20) = 'Participante'
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Usuarios (
        NombreCompleto, Correo, PasswordHash, Rol
    )
    VALUES (
        @NombreCompleto, @Correo, @PasswordHash, @Rol
    );

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdUsuario;
END;
GO

INSERT INTO Eventos (
    TituloTema, Expositor, LugarModalidad,
    FechaHora, DuracionHoras, CategoriaTI, Capacidad
)
VALUES
(
    'Desarrollo de API REST con ASP.NET Core',
    'Carlos Mendoza',
    'Modalidad virtual',
    DATEADD(DAY, 7, SYSDATETIME()),
    4,
    'Desarrollo de Software',
    50
),
(
    'Introduccion al Cloud Computing',
    'Andrea Torres',
    'Auditorio principal',
    DATEADD(DAY, 14, SYSDATETIME()),
    3,
    'Computacion en la Nube',
    40
),
(
    'Seguridad de Aplicaciones Web',
    'Miguel Ramirez',
    'Modalidad virtual',
    DATEADD(DAY, 21, SYSDATETIME()),
    5,
    'Ciberseguridad',
    30
);
GO

SELECT * FROM Eventos;
SELECT * FROM Participantes;
SELECT * FROM Inscripciones;
SELECT IdUsuario, NombreCompleto, Correo, Rol, Activo
FROM Usuarios;
SELECT * FROM vw_Eventos;

SELECT name AS ProcedimientoAlmacenado
FROM sys.procedures
ORDER BY name;
GO

IF COL_LENGTH('Inscripciones', 'IdUsuario') IS NULL
BEGIN
    ALTER TABLE Inscripciones
    ADD IdUsuario INT NULL;

    ALTER TABLE Inscripciones
    ADD CONSTRAINT FK_Inscripciones_Usuarios
    FOREIGN KEY (IdUsuario) REFERENCES Usuarios(IdUsuario);
END;
GO

IF COL_LENGTH('Inscripciones', 'Asistio') IS NULL
BEGIN
    ALTER TABLE Inscripciones
    ADD Asistio BIT NOT NULL DEFAULT 0,
        FechaAsistencia DATETIME2 NULL;
END;
GO

UPDATE I
SET I.IdUsuario = U.IdUsuario
FROM Inscripciones I
INNER JOIN Participantes P
    ON I.IdParticipante = P.IdParticipante
INNER JOIN Usuarios U
    ON P.Correo = U.Correo
WHERE I.IdUsuario IS NULL
AND U.Rol = 'Participante';
GO

CREATE OR ALTER PROCEDURE sp_RegistrarInscripcion
    @IdEvento INT,
    @Dni CHAR(8),
    @Nombres VARCHAR(100),
    @Apellidos VARCHAR(100),
    @Correo VARCHAR(150),
    @Telefono VARCHAR(20),
    @EmpresaUniversidad VARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Capacidad INT;
        DECLARE @IdParticipante INT;
        DECLARE @IdInscripcion INT;
        DECLARE @IdUsuario INT;
        DECLARE @CorreoExistente VARCHAR(150);

        SELECT @Capacidad = Capacidad
        FROM Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE IdEvento = @IdEvento
        AND Activo = 1
        AND FechaHora > SYSDATETIME();

        IF @Capacidad IS NULL
            THROW 50006, 'El evento no esta disponible.', 1;

        IF (
            SELECT COUNT(*)
            FROM Inscripciones
            WHERE IdEvento = @IdEvento
            AND Estado = 'Confirmada'
        ) >= @Capacidad
            THROW 50007, 'No existen vacantes disponibles.', 1;

        SELECT @IdUsuario = IdUsuario
        FROM Usuarios
        WHERE Correo = @Correo
        AND Rol = 'Participante'
        AND Activo = 1;

        SELECT
            @IdParticipante = IdParticipante,
            @CorreoExistente = Correo
        FROM Participantes WITH (UPDLOCK, HOLDLOCK)
        WHERE Dni = @Dni;

        IF @IdParticipante IS NULL
        BEGIN
            INSERT INTO Participantes (
                Dni, Nombres, Apellidos, Correo,
                Telefono, EmpresaUniversidad
            )
            VALUES (
                @Dni, @Nombres, @Apellidos, @Correo,
                @Telefono, @EmpresaUniversidad
            );

            SET @IdParticipante = CAST(SCOPE_IDENTITY() AS INT);
        END
        ELSE IF LOWER(@CorreoExistente) <> LOWER(@Correo)
        BEGIN
            THROW 50008, 'El DNI ya esta asociado a otro correo.', 1;
        END;

        IF EXISTS (
            SELECT 1
            FROM Inscripciones
            WHERE IdEvento = @IdEvento
            AND IdParticipante = @IdParticipante
            AND Estado = 'Confirmada'
        )
            THROW 50008, 'El participante ya esta inscrito.', 1;

        SELECT @IdInscripcion = IdInscripcion
        FROM Inscripciones
        WHERE IdEvento = @IdEvento
        AND IdParticipante = @IdParticipante;

        IF @IdInscripcion IS NULL
        BEGIN
            INSERT INTO Inscripciones (
                IdEvento, IdParticipante, IdUsuario
            )
            VALUES (
                @IdEvento, @IdParticipante, @IdUsuario
            );

            SET @IdInscripcion = CAST(SCOPE_IDENTITY() AS INT);
        END
        ELSE
        BEGIN
            UPDATE Inscripciones
            SET Estado = 'Confirmada',
                FechaRegistro = SYSDATETIME(),
                IdUsuario = @IdUsuario,
                Asistio = 0,
                FechaAsistencia = NULL
            WHERE IdInscripcion = @IdInscripcion;
        END;

        COMMIT;

        SELECT @IdInscripcion AS IdInscripcion,
               'Inscripcion registrada correctamente.' AS Mensaje;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_CancelarInscripcion
    @IdInscripcion INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @IdEvento INT;
    DECLARE @Capacidad INT;

    SELECT @IdEvento = IdEvento
    FROM Inscripciones
    WHERE IdInscripcion = @IdInscripcion;

    SELECT @Capacidad = Capacidad
    FROM Eventos WITH (UPDLOCK, HOLDLOCK)
    WHERE IdEvento = @IdEvento;

    UPDATE Inscripciones
    SET Estado = 'Cancelada'
    WHERE IdInscripcion = @IdInscripcion
    AND Estado = 'Confirmada'
    AND Asistio = 0;

    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50009, 'La inscripcion no puede ser cancelada.', 1;
    END;

    COMMIT;
END;
GO

CREATE OR ALTER PROCEDURE sp_MisInscripciones
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        I.IdInscripcion,
        I.IdEvento,
        E.TituloTema,
        E.Expositor,
        E.LugarModalidad,
        E.FechaHora,
        E.DuracionHoras,
        I.FechaRegistro,
        I.Estado,
        I.Asistio,
        I.FechaAsistencia
    FROM Inscripciones I
    INNER JOIN Eventos E
        ON I.IdEvento = E.IdEvento
    WHERE I.IdUsuario = @IdUsuario
    ORDER BY I.FechaRegistro DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_CancelarMiInscripcion
    @IdInscripcion INT,
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DECLARE @IdEvento INT;
    DECLARE @FechaHora DATETIME2;

    SELECT @IdEvento = IdEvento
    FROM Inscripciones
    WHERE IdInscripcion = @IdInscripcion
    AND IdUsuario = @IdUsuario;

    SELECT @FechaHora = FechaHora
    FROM Eventos WITH (UPDLOCK, HOLDLOCK)
    WHERE IdEvento = @IdEvento;

    UPDATE Inscripciones
    SET Estado = 'Cancelada'
    WHERE IdInscripcion = @IdInscripcion
    AND IdUsuario = @IdUsuario
    AND Estado = 'Confirmada'
    AND Asistio = 0
    AND @FechaHora > SYSDATETIME();

    IF @@ROWCOUNT = 0
    BEGIN
        ROLLBACK;
        THROW 50009, 'No es posible cancelar esta inscripcion.', 1;
    END;

    COMMIT;
END;
GO

CREATE OR ALTER PROCEDURE sp_ListarAsistencia
    @IdEvento INT,
    @Busqueda VARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        I.IdInscripcion,
        I.IdEvento,
        E.TituloTema,
        E.FechaHora,
        P.Dni,
        P.Nombres,
        P.Apellidos,
        P.Correo,
        I.FechaRegistro,
        I.Estado,
        I.Asistio,
        I.FechaAsistencia
    FROM Inscripciones I
    INNER JOIN Eventos E
        ON I.IdEvento = E.IdEvento
    INNER JOIN Participantes P
        ON I.IdParticipante = P.IdParticipante
    WHERE I.IdEvento = @IdEvento
    AND I.Estado = 'Confirmada'
    AND (
        @Busqueda IS NULL
        OR P.Dni LIKE '%' + @Busqueda + '%'
        OR CONCAT(P.Nombres, ' ', P.Apellidos)
            LIKE '%' + @Busqueda + '%'
    )
    ORDER BY P.Apellidos, P.Nombres;
END;
GO

CREATE OR ALTER PROCEDURE sp_MarcarAsistencia
    @IdInscripcion INT,
    @Asistio BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE I
    SET Asistio = @Asistio,
        FechaAsistencia = CASE
            WHEN @Asistio = 1 THEN SYSDATETIME()
            ELSE NULL
        END
    FROM Inscripciones I
    INNER JOIN Eventos E
        ON I.IdEvento = E.IdEvento
    WHERE I.IdInscripcion = @IdInscripcion
    AND I.Estado = 'Confirmada'
    AND (
        @Asistio = 0
        OR E.FechaHora <= DATEADD(MINUTE, 60, SYSDATETIME())
    );

    IF @@ROWCOUNT = 0
        THROW 50009, 'La asistencia no puede registrarse todavia.', 1;
END;
GO

CREATE OR ALTER PROCEDURE sp_ObtenerCertificado
    @IdInscripcion INT,
    @IdUsuario INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        I.IdInscripcion,
        CONCAT(P.Nombres, ' ', P.Apellidos) AS NombreCompleto,
        E.TituloTema,
        E.Expositor,
        E.FechaHora,
        E.DuracionHoras,
        I.FechaAsistencia
    FROM Inscripciones I
    INNER JOIN Participantes P
        ON I.IdParticipante = P.IdParticipante
    INNER JOIN Eventos E
        ON I.IdEvento = E.IdEvento
    WHERE I.IdInscripcion = @IdInscripcion
    AND I.Estado = 'Confirmada'
    AND I.Asistio = 1
    AND (
        @IdUsuario IS NULL
        OR I.IdUsuario = @IdUsuario
    );
END;
GO

CREATE OR ALTER PROCEDURE sp_DashboardEventos
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*)
         FROM Eventos WHERE Activo = 1) AS EventosActivos,

        (SELECT COUNT(*)
         FROM Participantes) AS TotalParticipantes,

        (SELECT COUNT(*)
         FROM Inscripciones
         WHERE Estado = 'Confirmada') AS InscripcionesConfirmadas,

        (SELECT COUNT(*)
         FROM Inscripciones
         WHERE Estado = 'Cancelada') AS InscripcionesCanceladas,

        (SELECT COUNT(*)
         FROM Inscripciones
         WHERE Asistio = 1
         AND Estado = 'Confirmada') AS TotalAsistencias,

        (SELECT ISNULL(SUM(Vacantes), 0)
         FROM vw_Eventos
         WHERE Activo = 1) AS VacantesDisponibles;

    SELECT
        E.IdEvento,
        E.TituloTema,
        E.Capacidad,
        E.Vacantes,
        SUM(CASE
            WHEN I.Estado = 'Confirmada' THEN 1
            ELSE 0
        END) AS Confirmadas,
        SUM(CASE
            WHEN I.Estado = 'Confirmada'
            AND I.Asistio = 1 THEN 1
            ELSE 0
        END) AS Asistencias
    FROM vw_Eventos E
    LEFT JOIN Inscripciones I
        ON E.IdEvento = I.IdEvento
    GROUP BY E.IdEvento,
             E.TituloTema,
             E.Capacidad,
             E.Vacantes
    ORDER BY E.IdEvento;
END;
GO

CREATE OR ALTER PROCEDURE sp_ExportarInscripciones
    @IdEvento INT = NULL,
    @Busqueda VARCHAR(150) = NULL,
    @Estado VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        I.IdInscripcion,
        E.TituloTema,
        P.Dni,
        P.Nombres,
        P.Apellidos,
        P.Correo,
        P.Telefono,
        P.EmpresaUniversidad,
        I.FechaRegistro,
        I.Estado,
        I.Asistio
    FROM Inscripciones I
    INNER JOIN Eventos E
        ON I.IdEvento = E.IdEvento
    INNER JOIN Participantes P
        ON I.IdParticipante = P.IdParticipante
    WHERE (@IdEvento IS NULL OR I.IdEvento = @IdEvento)
    AND (@Estado IS NULL OR I.Estado = @Estado)
    AND (
        @Busqueda IS NULL
        OR P.Dni LIKE '%' + @Busqueda + '%'
        OR CONCAT(P.Nombres, ' ', P.Apellidos)
            LIKE '%' + @Busqueda + '%'
    )
    ORDER BY I.FechaRegistro DESC;
END;
GO

SELECT * FROM Eventos;
SELECT * FROM Participantes;
SELECT * FROM Inscripciones;

EXEC sp_DashboardEventos;

SELECT name AS ProcedimientoAlmacenado
FROM sys.procedures
ORDER BY name;
GO

IF NOT EXISTS (
    SELECT 1 FROM Eventos
    WHERE TituloTema = 'Taller demostrativo de servicios web'
)
BEGIN
    INSERT INTO Eventos (
        TituloTema, Expositor, LugarModalidad,
        FechaHora, DuracionHoras, CategoriaTI, Capacidad
    )
    VALUES (
        'Taller demostrativo de servicios web',
        'Expositor de demostracion',
        'Laboratorio de computacion',
        DATEADD(MINUTE, 30, SYSDATETIME()),
        2,
        'Desarrollo de Software',
        20
    );
END;

DECLARE @IdEvento INT;

SELECT TOP 1 @IdEvento = IdEvento
FROM Eventos
WHERE TituloTema = 'Taller demostrativo de servicios web';

IF NOT EXISTS (
    SELECT 1 FROM Inscripciones I
    INNER JOIN Participantes P ON I.IdParticipante = P.IdParticipante
    WHERE I.IdEvento = @IdEvento
    AND P.Dni = '90000001'
)
BEGIN
    EXEC sp_RegistrarInscripcion
        @IdEvento, '90000001', 'Lucia', 'Demo',
        'lucia@example.test', '900000001', 'Institucion Demo';
END;

IF NOT EXISTS (
    SELECT 1 FROM Inscripciones I
    INNER JOIN Participantes P ON I.IdParticipante = P.IdParticipante
    WHERE I.IdEvento = @IdEvento
    AND P.Dni = '90000002'
)
BEGIN
    EXEC sp_RegistrarInscripcion
        @IdEvento, '90000002', 'Diego', 'Demo',
        'diego@example.test', '900000002', 'Institucion Demo';
END;

IF NOT EXISTS (
    SELECT 1 FROM Inscripciones I
    INNER JOIN Participantes P ON I.IdParticipante = P.IdParticipante
    WHERE I.IdEvento = @IdEvento
    AND P.Dni = '90000003'
)
BEGIN
    EXEC sp_RegistrarInscripcion
        @IdEvento, '90000003', 'Andrea', 'Demo',
        'andrea@example.test', '900000003', 'Institucion Demo';
END;

SELECT * FROM vw_Eventos;
SELECT * FROM Participantes;
SELECT * FROM Inscripciones;

EXEC sp_DashboardEventos;

GO

IF COL_LENGTH('dbo.Inscripciones', 'EstadoAsistencia') IS NULL
BEGIN
    ALTER TABLE Inscripciones
    ADD EstadoAsistencia VARCHAR(12) NOT NULL
        CONSTRAINT DF_Inscripciones_EstadoAsistencia
        DEFAULT 'Pendiente';

    EXEC('UPDATE Inscripciones
          SET EstadoAsistencia =
          CASE WHEN Asistio = 1
          THEN ''Presente'' ELSE ''Pendiente'' END');
END;
GO

IF COL_LENGTH('dbo.Inscripciones', 'CodigoCertificado') IS NULL
BEGIN
    ALTER TABLE Inscripciones
    ADD CodigoCertificado UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_Inscripciones_CodigoCertificado
        DEFAULT NEWID();
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = 'CK_Inscripciones_EstadoAsistencia'
)
BEGIN
    ALTER TABLE Inscripciones
    ADD CONSTRAINT CK_Inscripciones_EstadoAsistencia
    CHECK (
        (EstadoAsistencia = 'Presente' AND Asistio = 1)
        OR
        (EstadoAsistencia IN ('Pendiente', 'Falta') AND Asistio = 0)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Inscripciones')
    AND name = 'UX_Inscripciones_CodigoCertificado'
)
BEGIN
    CREATE UNIQUE INDEX UX_Inscripciones_CodigoCertificado
    ON Inscripciones(CodigoCertificado);
END;
GO

CREATE OR ALTER PROCEDURE sp_MarcarAsistencia
    @IdInscripcion INT,
    @Asistio BIT = NULL,
    @EstadoAsistencia VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @EstadoAsistencia = COALESCE(
        @EstadoAsistencia,
        CASE @Asistio
            WHEN 1 THEN 'Presente'
            WHEN 0 THEN 'Pendiente'
        END
    );

    IF @EstadoAsistencia IS NULL
        OR @EstadoAsistencia NOT IN ('Presente', 'Falta', 'Pendiente')
        THROW 50009, 'Estado de asistencia invalido.', 1;

    UPDATE I
    SET EstadoAsistencia = @EstadoAsistencia,
        Asistio = CASE
            WHEN @EstadoAsistencia = 'Presente' THEN 1
            ELSE 0
        END,
        FechaAsistencia = CASE
            WHEN @EstadoAsistencia = 'Pendiente' THEN NULL
            ELSE SYSDATETIME()
        END
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    WHERE I.IdInscripcion = @IdInscripcion
        AND I.Estado = 'Confirmada'
        AND (
            @EstadoAsistencia = 'Pendiente'
            OR (
                @EstadoAsistencia = 'Presente'
                AND E.FechaHora <= DATEADD(HOUR, 1, SYSDATETIME())
            )
            OR (
                @EstadoAsistencia = 'Falta'
                AND E.FechaHora <= SYSDATETIME()
            )
        );

    IF @@ROWCOUNT = 0
        THROW 50009, 'No es posible registrar la asistencia en este momento.', 1;

    SELECT @IdInscripcion AS IdInscripcion,
           @EstadoAsistencia AS EstadoAsistencia,
           'Asistencia actualizada.' AS Mensaje;
END;
GO

CREATE OR ALTER PROCEDURE sp_CancelarInscripcion
    @IdInscripcion INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Inscripciones
    SET Estado = 'Cancelada',
        Asistio = 0,
        FechaAsistencia = NULL
    WHERE IdInscripcion = @IdInscripcion
        AND Estado = 'Confirmada'
        AND EstadoAsistencia = 'Pendiente';

    IF @@ROWCOUNT = 0
        THROW 50008, 'No es posible cancelar esta inscripcion.', 1;
END;
GO

CREATE OR ALTER PROCEDURE sp_CancelarMiInscripcion
    @IdInscripcion INT,
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE I
    SET Estado = 'Cancelada',
        Asistio = 0,
        FechaAsistencia = NULL
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    WHERE I.IdInscripcion = @IdInscripcion
        AND I.IdUsuario = @IdUsuario
        AND I.Estado = 'Confirmada'
        AND I.EstadoAsistencia = 'Pendiente'
        AND E.FechaHora > SYSDATETIME();

    IF @@ROWCOUNT = 0
        THROW 50008, 'No es posible cancelar esta inscripcion.', 1;
END;
GO

CREATE OR ALTER PROCEDURE sp_ListarAsistencia
    @IdEvento INT,
    @Busqueda VARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT I.IdInscripcion,
           I.IdEvento,
           E.TituloTema,
           E.FechaHora,
           P.Dni,
           P.Nombres,
           P.Apellidos,
           P.Correo,
           P.Telefono,
           P.EmpresaUniversidad,
           I.FechaRegistro,
           I.Estado,
           I.Asistio,
           I.FechaAsistencia,
           I.EstadoAsistencia
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    INNER JOIN Participantes P
        ON P.IdParticipante = I.IdParticipante
    WHERE I.IdEvento = @IdEvento
        AND I.Estado = 'Confirmada'
        AND (
            NULLIF(@Busqueda, '') IS NULL
            OR CONCAT(P.Dni, ' ', P.Nombres, ' ',
                P.Apellidos, ' ', P.Correo)
                LIKE '%' + @Busqueda + '%'
        )
    ORDER BY P.Apellidos, P.Nombres;
END;
GO

CREATE OR ALTER PROCEDURE sp_MisInscripciones
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT I.IdInscripcion,
           I.IdEvento,
           E.TituloTema,
           E.Expositor,
           E.LugarModalidad,
           E.FechaHora,
           E.DuracionHoras,
           I.FechaRegistro,
           I.Estado,
           I.Asistio,
           I.FechaAsistencia,
           I.EstadoAsistencia
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    WHERE I.IdUsuario = @IdUsuario
    ORDER BY E.FechaHora DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_DashboardEventos
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM Eventos
            WHERE Activo = 1) AS EventosActivos,

        (SELECT COUNT(*) FROM Participantes)
            AS TotalParticipantes,

        (SELECT COUNT(*) FROM Inscripciones
            WHERE Estado = 'Confirmada')
            AS InscripcionesConfirmadas,

        (SELECT COUNT(*) FROM Inscripciones
            WHERE Estado = 'Cancelada')
            AS InscripcionesCanceladas,

        (SELECT COUNT(*) FROM Inscripciones
            WHERE Estado = 'Confirmada'
            AND EstadoAsistencia = 'Presente')
            AS TotalAsistencias,

        (SELECT COUNT(*) FROM Inscripciones
            WHERE Estado = 'Confirmada'
            AND EstadoAsistencia = 'Falta')
            AS TotalFaltas,

        (SELECT COUNT(*) FROM Inscripciones
            WHERE Estado = 'Confirmada'
            AND EstadoAsistencia = 'Pendiente')
            AS TotalPendientes,

        (SELECT ISNULL(SUM(Vacantes), 0) FROM vw_Eventos
            WHERE Activo = 1)
            AS VacantesDisponibles;

    SELECT E.IdEvento,
           E.TituloTema,
           E.Capacidad,
           E.Vacantes,
           COUNT(I.IdInscripcion) AS Confirmadas,
           SUM(CASE WHEN I.EstadoAsistencia = 'Presente'
               THEN 1 ELSE 0 END) AS Asistencias,
           SUM(CASE WHEN I.EstadoAsistencia = 'Falta'
               THEN 1 ELSE 0 END) AS Faltas,
           SUM(CASE WHEN I.EstadoAsistencia = 'Pendiente'
               THEN 1 ELSE 0 END) AS Pendientes
    FROM vw_Eventos E
    LEFT JOIN Inscripciones I
        ON E.IdEvento = I.IdEvento
        AND I.Estado = 'Confirmada'
    GROUP BY E.IdEvento, E.TituloTema,
             E.Capacidad, E.Vacantes
    ORDER BY E.IdEvento DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_ReporteInscripciones
    @IdEvento INT = NULL,
    @Busqueda VARCHAR(200) = NULL,
    @Estado VARCHAR(20) = NULL,
    @Pagina INT = 1,
    @Cantidad INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SET @Pagina = CASE
        WHEN @Pagina IS NULL OR @Pagina < 1 THEN 1
        ELSE @Pagina END;

    SET @Cantidad = CASE
        WHEN @Cantidad IS NULL OR @Cantidad < 1 THEN 10
        WHEN @Cantidad > 100 THEN 100
        ELSE @Cantidad END;

    SELECT I.IdInscripcion,
           I.IdEvento,
           E.TituloTema,
           P.Dni,
           P.Nombres,
           P.Apellidos,
           P.Correo,
           P.Telefono,
           P.EmpresaUniversidad,
           I.FechaRegistro,
           I.Estado,
           I.EstadoAsistencia
    INTO #Resultados
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    INNER JOIN Participantes P
        ON P.IdParticipante = I.IdParticipante
    WHERE (@IdEvento IS NULL OR @IdEvento = 0
           OR I.IdEvento = @IdEvento)
        AND (NULLIF(@Estado, '') IS NULL OR I.Estado = @Estado)
        AND (
            NULLIF(@Busqueda, '') IS NULL
            OR CONCAT(P.Dni, ' ', P.Nombres, ' ',
                P.Apellidos, ' ', P.Correo)
                LIKE '%' + @Busqueda + '%'
        );

    SELECT COUNT(*) AS TotalRegistros
    FROM #Resultados;

    SELECT *
    FROM #Resultados
    ORDER BY FechaRegistro DESC, IdInscripcion DESC
    OFFSET (CONVERT(BIGINT, @Pagina) - 1) * @Cantidad ROWS
    FETCH NEXT @Cantidad ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE sp_ExportarInscripciones
    @IdEvento INT = NULL,
    @Busqueda VARCHAR(200) = NULL,
    @Estado VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT I.IdInscripcion,
           I.IdEvento,
           E.TituloTema,
           P.Dni,
           P.Nombres,
           P.Apellidos,
           P.Correo,
           P.Telefono,
           P.EmpresaUniversidad,
           I.FechaRegistro,
           I.Estado,
           I.Asistio,
           I.EstadoAsistencia,
           I.FechaAsistencia
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    INNER JOIN Participantes P
        ON P.IdParticipante = I.IdParticipante
    WHERE (@IdEvento IS NULL OR @IdEvento = 0
           OR I.IdEvento = @IdEvento)
        AND (NULLIF(@Estado, '') IS NULL OR I.Estado = @Estado)
        AND (
            NULLIF(@Busqueda, '') IS NULL
            OR CONCAT(P.Dni, ' ', P.Nombres, ' ',
                P.Apellidos, ' ', P.Correo)
                LIKE '%' + @Busqueda + '%'
        )
    ORDER BY I.FechaRegistro DESC, I.IdInscripcion DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelCalendario
    @Inicio DATE,
    @Fin DATE,
    @IncluirInactivos BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT IdEvento,
           TituloTema,
           Expositor,
           LugarModalidad,
           FechaHora,
           DuracionHoras,
           CategoriaTI,
           Capacidad,
           Vacantes,
           Activo
    FROM vw_Eventos
    WHERE FechaHora >= @Inicio
        AND FechaHora < @Fin
        AND (Activo = 1 OR @IncluirInactivos = 1)
    ORDER BY FechaHora;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelParticipantes
    @Busqueda VARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT P.IdParticipante,
           P.Dni,
           P.Nombres,
           P.Apellidos,
           P.Correo,
           P.Telefono,
           P.EmpresaUniversidad,
           COUNT(I.IdInscripcion) AS Inscripciones,
           SUM(CASE WHEN I.Estado = 'Confirmada'
               AND I.EstadoAsistencia = 'Presente'
               THEN 1 ELSE 0 END) AS Presentes,
           SUM(CASE WHEN I.Estado = 'Confirmada'
               AND I.EstadoAsistencia = 'Falta'
               THEN 1 ELSE 0 END) AS Faltas
    FROM Participantes P
    LEFT JOIN Inscripciones I
        ON I.IdParticipante = P.IdParticipante
    WHERE NULLIF(@Busqueda, '') IS NULL
        OR CONCAT(P.Dni, ' ', P.Nombres, ' ',
            P.Apellidos, ' ', P.Correo)
            LIKE '%' + @Busqueda + '%'
    GROUP BY P.IdParticipante, P.Dni, P.Nombres,
        P.Apellidos, P.Correo, P.Telefono,
        P.EmpresaUniversidad
    ORDER BY P.Apellidos, P.Nombres;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelHistorial
    @IdParticipante INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT I.IdInscripcion,
           I.IdEvento,
           E.TituloTema,
           E.FechaHora,
           I.FechaRegistro,
           I.Estado,
           I.EstadoAsistencia
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    WHERE I.IdParticipante = @IdParticipante
    ORDER BY E.FechaHora DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelCertificados
    @IdUsuario INT = NULL,
    @IdInscripcion INT = NULL,
    @Codigo UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT I.IdInscripcion,
           I.CodigoCertificado,
           CONCAT(P.Nombres, ' ', P.Apellidos)
               AS NombreCompleto,
           E.TituloTema,
           E.Expositor,
           E.FechaHora,
           E.DuracionHoras,
           I.FechaAsistencia,
           CASE
               WHEN UPPER(E.TituloTema) LIKE '%CURSO%'
                   THEN 'CURSO'
               ELSE 'CAPACITACIÓN'
           END AS TipoCertificado
    FROM Inscripciones I
    INNER JOIN Eventos E ON E.IdEvento = I.IdEvento
    INNER JOIN Participantes P
        ON P.IdParticipante = I.IdParticipante
    WHERE I.Estado = 'Confirmada'
        AND I.EstadoAsistencia = 'Presente'
        AND (@IdUsuario IS NULL OR I.IdUsuario = @IdUsuario)
        AND (@IdInscripcion IS NULL
             OR I.IdInscripcion = @IdInscripcion)
        AND (@Codigo IS NULL OR I.CodigoCertificado = @Codigo)
    ORDER BY E.FechaHora DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelUsuarios
    @Busqueda VARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT IdUsuario,
           NombreCompleto,
           Correo,
           Rol,
           Activo
    FROM Usuarios
    WHERE NULLIF(@Busqueda, '') IS NULL
        OR CONCAT(NombreCompleto, ' ', Correo, ' ', Rol)
            LIKE '%' + @Busqueda + '%'
    ORDER BY NombreCompleto;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelUsuario
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT IdUsuario,
           NombreCompleto,
           Correo,
           Rol,
           Activo
    FROM Usuarios
    WHERE IdUsuario = @IdUsuario;
END;
GO

CREATE OR ALTER PROCEDURE sp_PanelActualizarUsuario
    @IdUsuario INT,
    @IdAdministrador INT,
    @Rol VARCHAR(20),
    @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @IdUsuario = @IdAdministrador
        THROW 50011, 'No puede modificar su propia cuenta.', 1;

    IF @Rol IS NULL OR @Rol NOT IN ('Administrador', 'Participante')
        THROW 50011, 'Rol invalido.', 1;

    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1 FROM Usuarios WITH (UPDLOCK, HOLDLOCK)
        WHERE IdUsuario = @IdAdministrador
            AND Rol = 'Administrador'
            AND Activo = 1
    )
        THROW 50011, 'Administrador no autorizado.', 1;

    UPDATE Usuarios
    SET Rol = @Rol,
        Activo = @Activo
    WHERE IdUsuario = @IdUsuario;

    IF @@ROWCOUNT = 0
        THROW 50011, 'Usuario no encontrado.', 1;

    COMMIT;

    SELECT @IdUsuario AS IdUsuario,
           'Usuario actualizado.' AS Mensaje;
END;
GO

SELECT * FROM Eventos;
SELECT * FROM Participantes;
SELECT * FROM Inscripciones;

SELECT IdUsuario, NombreCompleto, Correo, Rol, Activo
FROM Usuarios;

SELECT EstadoAsistencia, COUNT(*) AS Total
FROM Inscripciones
GROUP BY EstadoAsistencia;

SELECT name AS Procedimiento
FROM sys.procedures
WHERE name LIKE 'sp_Panel%'
ORDER BY name;
GO