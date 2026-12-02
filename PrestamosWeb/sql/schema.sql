CREATE DATABASE IF NOT EXISTS prestamos_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE prestamos_db;
SET NAMES utf8mb4;

CREATE TABLE IF NOT EXISTS usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    correo VARCHAR(150) NOT NULL UNIQUE,
    contrasena VARCHAR(255) NOT NULL,
    rol ENUM('normal', 'admin') NOT NULL DEFAULT 'normal'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS tipos_documento (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(50) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS nacionalidades (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(50) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS clientes (
    id INT AUTO_INCREMENT PRIMARY KEY,
    tipo_documento_id INT NOT NULL,
    nacionalidad_id INT NOT NULL,
    numero_documento VARCHAR(20) NOT NULL UNIQUE,
    nombres VARCHAR(100) NOT NULL,
    apellidos VARCHAR(100) NOT NULL,
    fecha_nacimiento DATE,
    estado_civil VARCHAR(20),
    correo VARCHAR(150),
    direccion VARCHAR(255),
    referencia_direccion VARCHAR(255),
    limite_credito DECIMAL(12,2) DEFAULT 0,
    clasificacion VARCHAR(10),
    estado ENUM('Activo','Inactivo') NOT NULL DEFAULT 'Activo',
    fecha_creacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    usuario_creacion VARCHAR(50),
    FOREIGN KEY (tipo_documento_id) REFERENCES tipos_documento(id),
    FOREIGN KEY (nacionalidad_id) REFERENCES nacionalidades(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS clientes_telefonos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NOT NULL,
    tipo VARCHAR(20) NOT NULL,
    numero VARCHAR(20) NOT NULL,
    principal BOOLEAN NOT NULL DEFAULT FALSE,
    FOREIGN KEY (cliente_id) REFERENCES clientes(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS clientes_garantes (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NOT NULL,
    garante_id INT NOT NULL,
    fecha_asignacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (cliente_id) REFERENCES clientes(id),
    FOREIGN KEY (garante_id) REFERENCES clientes(id),
    CHECK (cliente_id <> garante_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS clientes_familiares (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NOT NULL,
    tipo VARCHAR(30) NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    parentesco VARCHAR(50),
    telefono VARCHAR(20),
    direccion VARCHAR(255),
    FOREIGN KEY (cliente_id) REFERENCES clientes(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS clientes_laborales (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NOT NULL,
    empresa VARCHAR(150),
    cargo_ocupacion VARCHAR(100),
    tiempo_laborando VARCHAR(50),
    sueldo DECIMAL(12,2),
    telefono_empresa VARCHAR(20),
    direccion_empresa VARCHAR(255),
    FOREIGN KEY (cliente_id) REFERENCES clientes(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS clientes_referencias (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    telefono VARCHAR(20) NOT NULL,
    FOREIGN KEY (cliente_id) REFERENCES clientes(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS tipos_prestamo (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(50) NOT NULL,
    descripcion VARCHAR(255),
    estado ENUM('Activo','Inactivo') NOT NULL DEFAULT 'Activo'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO tipos_documento (nombre)
SELECT * FROM (SELECT 'Cédula' AS nombre) AS tmp
WHERE NOT EXISTS (SELECT 1 FROM tipos_documento WHERE nombre = 'Cédula');

INSERT INTO tipos_documento (nombre)
SELECT * FROM (SELECT 'Pasaporte' AS nombre) AS tmp
WHERE NOT EXISTS (SELECT 1 FROM tipos_documento WHERE nombre = 'Pasaporte');

INSERT INTO tipos_documento (nombre)
SELECT * FROM (SELECT 'RNC' AS nombre) AS tmp
WHERE NOT EXISTS (SELECT 1 FROM tipos_documento WHERE nombre = 'RNC');

INSERT INTO nacionalidades (nombre)
SELECT nombre FROM (
    SELECT 'Dominicana' AS nombre UNION ALL
    SELECT 'Estadounidense' UNION ALL
    SELECT 'Haitiana' UNION ALL
    SELECT 'Venezolana' UNION ALL
    SELECT 'Colombiana'
) AS tmp
WHERE NOT EXISTS (SELECT 1 FROM nacionalidades n WHERE n.nombre = tmp.nombre);
INSERT INTO usuarios (nombre, correo, contrasena, rol)
SELECT 'admin', 'admin@demo.com', 'admin123', 'admin'
WHERE NOT EXISTS (SELECT 1 FROM usuarios);
