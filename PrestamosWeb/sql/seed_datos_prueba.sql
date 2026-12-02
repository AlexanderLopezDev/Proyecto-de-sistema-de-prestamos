USE prestamos_db;
SET NAMES utf8mb4;

INSERT INTO tipos_prestamo (nombre, descripcion, estado) VALUES
('Personal', 'Préstamo de uso libre para necesidades personales', 'Activo'),
('Vehículo', 'Préstamo para compra de vehículo', 'Activo'),
('Comercial', 'Préstamo para negocios y comercios', 'Activo');

-- Cliente 1
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'001-1111111-1', 'Juan Carlos', 'Pérez Martínez', '1990-03-15', 'Soltero', 'juan.perez@correo.com',
'Av. Independencia #45, Santiago', 'Frente a la farmacia Carol', 50000.00, 'A', 'Activo', 'admin');
SET @c1 = LAST_INSERT_ID();

-- Cliente 2
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'001-2222222-2', 'María Fernanda', 'Gómez Rosario', '1988-07-22', 'Casado', 'maria.gomez@correo.com',
'Calle Duarte #12, Santo Domingo', 'Casa azul, al lado del colmado', 75000.00, 'A', 'Activo', 'admin');
SET @c2 = LAST_INSERT_ID();

-- Cliente 3
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'001-3333333-3', 'Pedro Antonio', 'Ruiz Sánchez', '1995-11-02', 'Soltero', 'pedro.ruiz@correo.com',
'Calle Mella #88, Santiago', 'Edificio verde, apartamento 2B', 30000.00, 'B', 'Activo', 'admin');
SET @c3 = LAST_INSERT_ID();

-- Cliente 4
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Pasaporte'), (SELECT id FROM nacionalidades WHERE nombre='Estadounidense'),
'P1234567', 'Ana Lucía', 'Fernández Castillo', '1992-01-30', 'Soltero', 'ana.fernandez@correo.com',
'Av. 27 de Febrero #200, Santo Domingo', 'Torre Caribe, piso 5', 100000.00, 'A', 'Activo', 'admin');
SET @c4 = LAST_INSERT_ID();

-- Cliente 5
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'001-4444444-4', 'Carlos Manuel', 'Jiménez Peña', '1985-05-18', 'Divorciado', 'carlos.jimenez@correo.com',
'Calle Restauración #33, Santiago', 'Casa de dos pisos, portón negro', 40000.00, 'B', 'Activo', 'admin');
SET @c5 = LAST_INSERT_ID();

-- Cliente 6
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'001-5555555-5', 'Rosa Altagracia', 'Reyes Vargas', '1979-09-09', 'Casado', 'rosa.reyes@correo.com',
'Calle Sabana Larga #19, Santiago', 'Frente al parque', 60000.00, 'A', 'Activo', 'admin');
SET @c6 = LAST_INSERT_ID();

-- Cliente 7
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='RNC'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'1-01-99999-1', 'Luis Alberto', 'Díaz Morel', '1982-12-01', 'Soltero', 'luis.diaz@correo.com',
'Av. Estrella Sadhalá #5, Santiago', 'Plaza comercial, local 3', 150000.00, 'A', 'Activo', 'admin');
SET @c7 = LAST_INSERT_ID();

-- Cliente 8
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Dominicana'),
'001-6666666-6', 'Carmen Yolanda', 'Santos Batista', '1970-04-25', 'Viudo', 'carmen.santos@correo.com',
'Calle Las Carreras #77, Santiago', 'Casa amarilla', 25000.00, 'C', 'Inactivo', 'admin');
SET @c8 = LAST_INSERT_ID();

-- Cliente 9
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Haitiana'),
'001-7777777-7', 'Francisco Javier', 'Mejía Torres', '1993-06-14', 'Soltero', 'francisco.mejia@correo.com',
'Calle 30 de Marzo #8, Santiago', 'Residencial Los Jardines, edificio 2', 35000.00, 'B', 'Activo', 'admin');
SET @c9 = LAST_INSERT_ID();

-- Cliente 10
INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos, fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
VALUES ((SELECT id FROM tipos_documento WHERE nombre='Cédula'), (SELECT id FROM nacionalidades WHERE nombre='Venezolana'),
'001-8888888-8', 'Gabriela Isabel', 'Paulino Cruz', '1997-02-28', 'Soltero', 'gabriela.paulino@correo.com',
'Av. Juan Pablo Duarte #150, Santiago', 'Cerca del colmado Lupe', 45000.00, 'B', 'Activo', 'admin');
SET @c10 = LAST_INSERT_ID();

INSERT INTO clientes_telefonos (cliente_id, tipo, numero, principal) VALUES
(@c1, 'Celular', '809-555-1001', 1),
(@c1, 'Casa', '809-555-1002', 0),
(@c2, 'Celular', '809-555-2001', 1),
(@c3, 'Celular', '809-555-3001', 1),
(@c3, 'Trabajo', '809-555-3002', 0),
(@c4, 'Celular', '809-555-4001', 1),
(@c5, 'Celular', '809-555-5001', 1),
(@c6, 'Celular', '809-555-6001', 1),
(@c6, 'Casa', '809-555-6002', 0),
(@c7, 'Celular', '809-555-7001', 1),
(@c7, 'Trabajo', '809-555-7002', 0),
(@c8, 'Celular', '809-555-8001', 1),
(@c9, 'Celular', '809-555-9001', 1),
(@c10, 'Celular', '809-555-0001', 1);

INSERT INTO clientes_laborales (cliente_id, empresa, cargo_ocupacion, tiempo_laborando, sueldo, telefono_empresa, direccion_empresa) VALUES
(@c1, 'Banco Popular', 'Analista de Crédito', '3 años', 45000.00, '809-544-1000', 'Av. John F. Kennedy, Santo Domingo'),
(@c2, 'Claro Dominicana', 'Supervisora de Ventas', '5 años', 60000.00, '809-544-2000', 'Av. 27 de Febrero, Santo Domingo'),
(@c3, 'Independiente', 'Comerciante', '2 años', 28000.00, '', 'Calle Mella #88, Santiago'),
(@c4, 'Hospital Regional', 'Enfermera', '4 años', 55000.00, '809-544-4000', 'Av. Estrella Sadhalá, Santiago'),
(@c5, 'Constructora Caribe', 'Ingeniero Civil', '6 años', 70000.00, '809-544-5000', 'Av. Juan Pablo Duarte, Santiago'),
(@c6, 'Ministerio de Educación', 'Maestra', '10 años', 50000.00, '809-544-6000', 'Calle Sabana Larga, Santiago'),
(@c7, 'Comercial Díaz SRL', 'Propietario', '8 años', 120000.00, '809-544-7000', 'Av. Estrella Sadhalá #5, Santiago'),
(@c8, 'Jubilada', 'Jubilada', '-', 15000.00, '', 'Calle Las Carreras #77, Santiago'),
(@c9, 'Zona Franca Santiago', 'Operario', '1 año', 22000.00, '809-544-9000', 'Zona Franca, Santiago'),
(@c10, 'Salón de Belleza Gaby', 'Estilista', '3 años', 32000.00, '809-544-0000', 'Av. Juan Pablo Duarte #150, Santiago');

INSERT INTO clientes_garantes (cliente_id, garante_id) VALUES
(@c3, @c1),   -- Pedro tiene como garante a Juan
(@c5, @c2),   -- Carlos tiene como garante a María
(@c9, @c6);   -- Francisco tiene como garante a Rosa

INSERT INTO clientes_familiares (cliente_id, tipo, nombre, parentesco, telefono, direccion) VALUES
(@c1, 'Cercano', 'Rosa Martínez', 'Madre', '809-555-1100', 'Calle Duarte #10, Santiago'),
(@c2, 'Cercano', 'José Gómez', 'Esposo', '809-555-2100', 'Calle Duarte #12, Santo Domingo'),
(@c5, 'Cercano', 'Ana Peña', 'Hermana', '809-555-5100', 'Calle Restauración #35, Santiago'),
(@c5, 'NoConvive', 'Pedro Jiménez', 'Padre', '809-555-5101', 'Calle Mella #20, Santiago'),
(@c7, 'Cercano', 'Elena Morel', 'Esposa', '809-555-7100', 'Av. Estrella Sadhalá #5, Santiago'),
(@c9, 'Cercano', 'Marie Torres', 'Madre', '809-555-9100', 'Calle 30 de Marzo #10, Santiago');

INSERT INTO clientes_referencias (cliente_id, nombre, telefono) VALUES
(@c1, 'Miguel Ángel Soto', '809-555-1200'),
(@c1, 'Lucía Fernández', '809-555-1201'),
(@c2, 'Rafael Core', '809-555-2200'),
(@c2, 'Yolanda Piña', '809-555-2201'),
(@c3, 'Esteban Vargas', '809-555-3200'),
(@c3, 'Carmen Ureña', '809-555-3201'),
(@c7, 'Manuel Castro', '809-555-7200'),
(@c7, 'Doris Almonte', '809-555-7201');
