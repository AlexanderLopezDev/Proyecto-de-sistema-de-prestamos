using System;
using System.Collections.Generic;
using MySqlConnector;

namespace GestionPrestamos
{
    public class ClienteConsultaDto
    {
        public int Id { get; set; }
        public string NumeroDocumento { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string TelefonoPrincipal { get; set; } = string.Empty;
        public decimal LimiteCredito { get; set; }
        public string Clasificacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
    }

    public class PrestamoConsultaDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public int ClienteId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string TipoPrestamo { get; set; } = string.Empty;
        public string TipoPlazo { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public decimal CapitalPendiente { get; set; }
        public decimal MoraPendiente { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class CuotaConsultaDto
    {
        public int Id { get; set; }
        public int NumeroCuota { get; set; }
        public DateTime FechaPago { get; set; }
        public decimal Capital { get; set; }
        public decimal Interes { get; set; }
        public decimal Seguro { get; set; }
        public decimal MoraAcumulada { get; set; }
        public decimal ValorCuota { get; set; }
        public decimal Balance { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class ReciboConsultaDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string TipoPago { get; set; } = string.Empty;
        public decimal MontoRecibido { get; set; }
        public decimal TotalMora { get; set; }
        public decimal TotalInteres { get; set; }
        public decimal TotalSeguro { get; set; }
        public decimal TotalCapital { get; set; }
        public decimal BalancePosterior { get; set; }
        public string FormatoImpreso { get; set; } = string.Empty;
    }

    public class ConsultasService
    {
        private readonly string _connectionString;

        public ConsultasService(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        // 1. Buscar clientes por nombre, apellido o documento
        public List<ClienteConsultaDto> BuscarClientes(string filtro = "")
        {
            var lista = new List<ClienteConsultaDto>();
            const string sql = @"
                SELECT
                    c.id,
                    c.numero_documento,
                    CONCAT(c.nombres, ' ', c.apellidos) AS nombre_completo,
                    IFNULL(c.correo, '') AS correo,
                    IFNULL((
                        SELECT t.numero
                        FROM clientes_telefonos t
                        WHERE t.cliente_id = c.id
                        ORDER BY t.principal DESC, t.id ASC
                        LIMIT 1
                    ), '') AS telefono_principal,
                    c.limite_credito,
                    c.clasificacion,
                    c.estado
                FROM clientes c
                WHERE (@filtro = ''
                    OR c.numero_documento LIKE @likeFiltro
                    OR c.nombres LIKE @likeFiltro
                    OR c.apellidos LIKE @likeFiltro)
                ORDER BY c.nombres, c.apellidos;";

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var cmd = new MySqlCommand(sql, conn);
            string limpio = (filtro ?? string.Empty).Trim();
            cmd.Parameters.AddWithValue("@filtro", limpio);
            cmd.Parameters.AddWithValue("@likeFiltro", $"%{limpio}%");

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new ClienteConsultaDto
                {
                    Id = reader.GetInt32("id"),
                    NumeroDocumento = reader.GetString("numero_documento"),
                    NombreCompleto = reader.GetString("nombre_completo"),
                    Correo = reader.GetString("correo"),
                    TelefonoPrincipal = reader.GetString("telefono_principal"),
                    LimiteCredito = reader.GetDecimal("limite_credito"),
                    Clasificacion = reader.GetString("clasificacion"),
                    Estado = reader.GetString("estado")
                });
            }

            return lista;
        }

        // 2. Buscar préstamos por número de préstamo, nombre o documento del cliente
        public List<PrestamoConsultaDto> BuscarPrestamos(string filtro = "", string? estado = null)
        {
            var lista = new List<PrestamoConsultaDto>();
            const string sql = @"
                SELECT
                    p.id,
                    p.numero,
                    p.cliente_id,
                    CONCAT(c.nombres, ' ', c.apellidos) AS cliente_nombre,
                    c.numero_documento,
                    tp.nombre AS tipo_prestamo,
                    tpl.nombre AS tipo_plazo,
                    p.monto,
                    p.capital_pendiente,
                    IFNULL((
                        SELECT SUM(GREATEST(cu.mora_acumulada - cu.mora_pagada, 0))
                        FROM prestamos_cuotas cu
                        WHERE cu.prestamo_id = p.id
                    ), 0.00) AS mora_pendiente,
                    p.estado
                FROM prestamos p
                INNER JOIN clientes c ON c.id = p.cliente_id
                INNER JOIN tipos_prestamo tp ON tp.id = p.tipo_prestamo_id
                INNER JOIN tipos_plazo tpl ON tpl.id = p.tipo_plazo_id
                WHERE (@filtro = ''
                    OR p.numero LIKE @likeFiltro
                    OR c.numero_documento LIKE @likeFiltro
                    OR c.nombres LIKE @likeFiltro
                    OR c.apellidos LIKE @likeFiltro)
                  AND (@estado IS NULL OR @estado = '' OR p.estado = @estado)
                ORDER BY p.id DESC;";

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var cmd = new MySqlCommand(sql, conn);
            string limpio = (filtro ?? string.Empty).Trim();
            cmd.Parameters.AddWithValue("@filtro", limpio);
            cmd.Parameters.AddWithValue("@likeFiltro", $"%{limpio}%");
            cmd.Parameters.AddWithValue("@estado", (object?)estado ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new PrestamoConsultaDto
                {
                    Id = reader.GetInt32("id"),
                    Numero = reader.GetString("numero"),
                    ClienteId = reader.GetInt32("cliente_id"),
                    ClienteNombre = reader.GetString("cliente_nombre"),
                    NumeroDocumento = reader.GetString("numero_documento"),
                    TipoPrestamo = reader.GetString("tipo_prestamo"),
                    TipoPlazo = reader.GetString("tipo_plazo"),
                    Monto = reader.GetDecimal("monto"),
                    CapitalPendiente = reader.GetDecimal("capital_pendiente"),
                    MoraPendiente = reader.GetDecimal("mora_pendiente"),
                    Estado = reader.GetString("estado")
                });
            }

            return lista;
        }

        // 3. Consultar cuotas de un préstamo
        public List<CuotaConsultaDto> ObtenerCuotasPorPrestamo(int prestamoId)
        {
            var lista = new List<CuotaConsultaDto>();
            const string sql = @"
                SELECT
                    id,
                    numero_cuota,
                    fecha_pago,
                    capital,
                    interes,
                    seguro,
                    mora_acumulada,
                    valor_cuota,
                    balance,
                    estado
                FROM prestamos_cuotas
                WHERE prestamo_id = @prestamoId
                ORDER BY numero_cuota ASC;";

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@prestamoId", prestamoId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new CuotaConsultaDto
                {
                    Id = reader.GetInt32("id"),
                    NumeroCuota = reader.GetInt32("numero_cuota"),
                    FechaPago = reader.GetDateTime("fecha_pago"),
                    Capital = reader.GetDecimal("capital"),
                    Interes = reader.GetDecimal("interes"),
                    Seguro = reader.GetDecimal("seguro"),
                    MoraAcumulada = reader.GetDecimal("mora_acumulada"),
                    ValorCuota = reader.GetDecimal("valor_cuota"),
                    Balance = reader.GetDecimal("balance"),
                    Estado = reader.GetString("estado")
                });
            }

            return lista;
        }

        // 4. Consultar historial de recibos de un préstamo
        public List<ReciboConsultaDto> ObtenerRecibosPorPrestamo(int prestamoId)
        {
            var lista = new List<ReciboConsultaDto>();
            const string sql = @"
                SELECT
                    id,
                    numero,
                    fecha,
                    tipo_pago,
                    monto_recibido,
                    total_mora,
                    total_interes,
                    total_seguro,
                    total_capital,
                    balance_posterior,
                    formato_impreso
                FROM recibos_ingreso
                WHERE prestamo_id = @prestamoId
                ORDER BY fecha DESC, id DESC;";

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@prestamoId", prestamoId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new ReciboConsultaDto
                {
                    Id = reader.GetInt32("id"),
                    Numero = reader.GetString("numero"),
                    Fecha = reader.GetDateTime("fecha"),
                    TipoPago = reader.GetString("tipo_pago"),
                    MontoRecibido = reader.GetDecimal("monto_recibido"),
                    TotalMora = reader.GetDecimal("total_mora"),
                    TotalInteres = reader.GetDecimal("total_interes"),
                    TotalSeguro = reader.GetDecimal("total_seguro"),
                    TotalCapital = reader.GetDecimal("total_capital"),
                    BalancePosterior = reader.GetDecimal("balance_posterior"),
                    FormatoImpreso = reader.GetString("formato_impreso")
                });
            }

            return lista;
        }

        // 5. Consultar préstamos activos de un cliente (para renovación, máximo 3 en pantalla)
        public List<PrestamoConsultaDto> ObtenerPrestamosActivosCliente(int clienteId)
        {
            var lista = new List<PrestamoConsultaDto>();
            const string sql = @"
                SELECT
                    p.id,
                    p.numero,
                    p.cliente_id,
                    CONCAT(c.nombres, ' ', c.apellidos) AS cliente_nombre,
                    c.numero_documento,
                    tp.nombre AS tipo_prestamo,
                    tpl.nombre AS tipo_plazo,
                    p.monto,
                    p.capital_pendiente,
                    IFNULL((
                        SELECT SUM(GREATEST(cu.mora_acumulada - cu.mora_pagada, 0))
                        FROM prestamos_cuotas cu
                        WHERE cu.prestamo_id = p.id
                    ), 0.00) AS mora_pendiente,
                    p.estado
                FROM prestamos p
                INNER JOIN clientes c ON c.id = p.cliente_id
                INNER JOIN tipos_prestamo tp ON tp.id = p.tipo_prestamo_id
                INNER JOIN tipos_plazo tpl ON tpl.id = p.tipo_plazo_id
                WHERE p.cliente_id = @clienteId
                  AND p.estado = 'Activo'
                ORDER BY p.id ASC;";

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@clienteId", clienteId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new PrestamoConsultaDto
                {
                    Id = reader.GetInt32("id"),
                    Numero = reader.GetString("numero"),
                    ClienteId = reader.GetInt32("cliente_id"),
                    ClienteNombre = reader.GetString("cliente_nombre"),
                    NumeroDocumento = reader.GetString("numero_documento"),
                    TipoPrestamo = reader.GetString("tipo_prestamo"),
                    TipoPlazo = reader.GetString("tipo_plazo"),
                    Monto = reader.GetDecimal("monto"),
                    CapitalPendiente = reader.GetDecimal("capital_pendiente"),
                    MoraPendiente = reader.GetDecimal("mora_pendiente"),
                    Estado = reader.GetString("estado")
                });
            }

            return lista;
        }
    }
}