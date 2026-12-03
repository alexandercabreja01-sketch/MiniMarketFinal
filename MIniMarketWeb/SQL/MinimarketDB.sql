/* ============================================================
   Minimarket - Script de base de datos (SQL Server)
   Se puede ejecutar varias veces sin problema:
   - Crea la base de datos y las tablas SOLO si no existen.
   - Inserta datos de ejemplo SOLO si las tablas están vacías.
   - Encripta (SHA-256) las contraseñas que estén en texto normal.
   ============================================================ */

IF DB_ID('MinimarketDB') IS NULL
    CREATE DATABASE MinimarketDB;
GO

USE MinimarketDB;
GO

/* ---------- TABLAS ---------- */

IF OBJECT_ID('dbo.Usuarios') IS NULL
CREATE TABLE Usuarios (
    IdUsuario INT IDENTITY(1,1) PRIMARY KEY,
    Nombre    VARCHAR(100) NOT NULL,
    Correo    VARCHAR(100) NOT NULL UNIQUE,
    Clave     VARCHAR(100) NOT NULL,          -- aquí se guarda la contraseña ENCRIPTADA
    Rol       VARCHAR(20)  NOT NULL,          -- 'Admin' o 'Cajero'
    Estado    BIT NOT NULL DEFAULT 1
);
GO

IF OBJECT_ID('dbo.Categorias') IS NULL
CREATE TABLE Categorias (
    IdCategoria INT IDENTITY(1,1) PRIMARY KEY,
    Nombre      VARCHAR(50) NOT NULL,
    Estado      BIT NOT NULL DEFAULT 1
);
GO

IF OBJECT_ID('dbo.Productos') IS NULL
CREATE TABLE Productos (
    IdProducto  INT IDENTITY(1,1) PRIMARY KEY,
    Codigo      VARCHAR(50)  NOT NULL UNIQUE,
    Nombre      VARCHAR(100) NOT NULL,
    IdCategoria INT NOT NULL FOREIGN KEY REFERENCES Categorias(IdCategoria),
    Precio      DECIMAL(10,2) NOT NULL,
    StockActual INT NOT NULL DEFAULT 0,
    StockMinimo INT NOT NULL DEFAULT 0,
    Estado      BIT NOT NULL DEFAULT 1
);
GO

IF OBJECT_ID('dbo.Ventas') IS NULL
CREATE TABLE Ventas (
    IdVenta       INT IDENTITY(1,1) PRIMARY KEY,
    NumeroFactura VARCHAR(20) NOT NULL,
    FechaVenta    DATETIME NOT NULL DEFAULT GETDATE(),
    IdUsuario     INT NOT NULL FOREIGN KEY REFERENCES Usuarios(IdUsuario),
    NombreCliente VARCHAR(100) NULL,
    Total         DECIMAL(10,2) NOT NULL
);
GO

IF OBJECT_ID('dbo.DetalleVentas') IS NULL
CREATE TABLE DetalleVentas (
    IdDetalle      INT IDENTITY(1,1) PRIMARY KEY,
    IdVenta        INT NOT NULL FOREIGN KEY REFERENCES Ventas(IdVenta) ON DELETE CASCADE,
    IdProducto     INT NOT NULL FOREIGN KEY REFERENCES Productos(IdProducto),
    Cantidad       INT NOT NULL,
    PrecioUnitario DECIMAL(10,2) NOT NULL,
    SubTotal       DECIMAL(10,2) NOT NULL
);
GO

/* ---------- DATOS DE EJEMPLO (solo si las tablas están vacías) ---------- */

-- Contraseña de ambos usuarios: 123456 (guardada encriptada con SHA-256)
IF NOT EXISTS (SELECT 1 FROM Usuarios)
INSERT INTO Usuarios (Nombre, Correo, Clave, Rol) VALUES
('Administrador', 'admin@admin.com',        CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), 'Admin'),
('Cajero Uno',     'cajero@minimarket.com', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), 'Cajero');
GO

IF NOT EXISTS (SELECT 1 FROM Categorias)
INSERT INTO Categorias (Nombre) VALUES ('Bebidas'), ('Lacteos'), ('Abarrotes');
GO

IF NOT EXISTS (SELECT 1 FROM Productos)
INSERT INTO Productos (Codigo, Nombre, IdCategoria, Precio, StockActual, StockMinimo) VALUES
('BEB-001', 'Agua 500ml',      (SELECT IdCategoria FROM Categorias WHERE Nombre = 'Bebidas'),   25.00, 100, 20),
('BEB-002', 'Refresco 2L',     (SELECT IdCategoria FROM Categorias WHERE Nombre = 'Bebidas'),   95.00,  40, 10),
('LAC-001', 'Leche 1L',        (SELECT IdCategoria FROM Categorias WHERE Nombre = 'Lacteos'),   85.00,   8, 10),
('LAC-002', 'Queso blanco 1lb',(SELECT IdCategoria FROM Categorias WHERE Nombre = 'Lacteos'),  180.00,  15,  5),
('ABA-001', 'Arroz 5lb',       (SELECT IdCategoria FROM Categorias WHERE Nombre = 'Abarrotes'),210.00,  50, 15),
('ABA-002', 'Habichuelas 1lb', (SELECT IdCategoria FROM Categorias WHERE Nombre = 'Abarrotes'), 70.00,   4,  8);
GO

/* ---------- LIMPIEZA (por si ya tenías una base de datos anterior) ---------- */

-- Si había contraseñas en texto normal, se encriptan (las encriptadas miden 64 caracteres)
UPDATE Usuarios SET Clave = CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', Clave), 2) WHERE LEN(Clave) <> 64;

-- Estados vacíos pasan a "activo"
UPDATE Usuarios   SET Estado = 1 WHERE Estado IS NULL;
UPDATE Categorias SET Estado = 1 WHERE Estado IS NULL;
UPDATE Productos  SET Estado = 1 WHERE Estado IS NULL;

-- Subtotales que quedaron en 0 se recalculan
UPDATE DetalleVentas SET SubTotal = Cantidad * PrecioUnitario WHERE SubTotal = 0;
GO
