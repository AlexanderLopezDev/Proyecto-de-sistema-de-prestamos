using System;
using System.Collections.Generic;
using MySqlConnector;
using PrestamosWeb.Models;

namespace PrestamosWeb.Infra
{
    public class PrestamosService
    {
        private readonly string _connectionString;

        public PrestamosService(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Valida y registra un nuevo préstamo junto con su calendario de cuotas en una sola transacción.
        /// </summary>
        public int RegistrarPrestamo(CrearPrestamoRequest request)
        {
            ValidarSolicitud(request);

            // Cálculo de interés simple total y distribución por cuota
            decimal interesTotal = Math.Round(request.MontoSolicitado * (request.TasaInteresAnual / 100m), 2);
            decimal totalAPagar = request.MontoSolicitado + interesTotal;
            decimal capitalPorCuota = Math.Round(request.MontoSolicitado / request.CantidadCuotas, 2);
            decimal interesPorCuota = Math.Round(interesTotal / request.CantidadCuotas, 2);
            decimal montoCuota = Math.Round(totalAPagar / request.CantidadCuotas, 2);

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var transaction = connection.BeginTransaction();
            try
            {
                // 1. Verificar que el cliente exista
                using (var checkCliente = new MySqlCommand(
                    "SELECT COUNT(*) FROM clientes WHERE cliente_id = @clienteId;", connection, transaction))
                {
                    checkCliente.Parameters.AddWithValue("@clienteId", request.ClienteId);
                    long existe = Convert.ToInt64(checkCliente.ExecuteScalar());
                    if (existe == 0)
                    {
                        throw new InvalidOperationException("El cliente seleccionado no existe en la base de datos.");
                    }
                }

                // 2. Insertar cabecera del préstamo
                int nuevoPrestamoId;
                const string sqlPrestamo = @"
                    INSERT INTO prestamos
                        (cliente_id, tipo_prestamo_id, plazo_id, monto_capital, tasa_interes,
                         cantidad_cuotas, monto_cuota, saldo_pendiente, fecha_inicio, estado, observaciones)
                    VALUES
                        (@clienteId, @tipoPrestamoId, @plazoId, @montoCapital, @tasaInteres,
                         @cantidadCuotas, @montoCuota, @saldoPendiente, @fechaInicio, 'Activo', @observaciones);
                    SELECT LAST_INSERT_ID();";

                using (var cmdPrestamo = new MySqlCommand(sqlPrestamo, connection, transaction))
                {
                    cmdPrestamo.Parameters.AddWithValue("@clienteId", request.ClienteId);
                    cmdPrestamo.Parameters.AddWithValue("@tipoPrestamoId", request.TipoPrestamoId);
                    cmdPrestamo.Parameters.AddWithValue("@plazoId", request.PlazoId);
                    cmdPrestamo.Parameters.AddWithValue("@montoCapital", request.MontoSolicitado);
                    cmdPrestamo.Parameters.AddWithValue("@tasaInteres", request.TasaInteresAnual);
                    cmdPrestamo.Parameters.AddWithValue("@cantidadCuotas", request.CantidadCuotas);
                    cmdPrestamo.Parameters.AddWithValue("@montoCuota", montoCuota);
                    cmdPrestamo.Parameters.AddWithValue("@saldoPendiente", totalAPagar);
                    cmdPrestamo.Parameters.AddWithValue("@fechaInicio", request.FechaInicio.Date);
                    cmdPrestamo.Parameters.AddWithValue("@observaciones", (object?)request.Observaciones ?? DBNull.Value);

                    nuevoPrestamoId = Convert.ToInt32(cmdPrestamo.ExecuteScalar());
                }

                // 3. Generar todas las cuotas mensuales automáticamente
                const string sqlCuota = @"
                    INSERT INTO cuotas_prestamo
                        (prestamo_id, numero_cuota, fecha_vencimiento, monto_capital,
                         monto_interes, monto_total, monto_pagado, estado)
                    VALUES
                        (@prestamoId, @numeroCuota, @fechaVencimiento, @montoCapital,
                         @montoInteres, @montoTotal, 0, 'Pendiente');";

                for (int i = 1; i <= request.CantidadCuotas; i++)
                {
                    using var cmdCuota = new MySqlCommand(sqlCuota, connection, transaction);
                    cmdCuota.Parameters.AddWithValue("@prestamoId", nuevoPrestamoId);
                    cmdCuota.Parameters.AddWithValue("@numeroCuota", i);
                    cmdCuota.Parameters.AddWithValue("@fechaVencimiento", request.FechaInicio.Date.AddMonths(i));
                    cmdCuota.Parameters.AddWithValue("@montoCapital", capitalPorCuota);
                    cmdCuota.Parameters.AddWithValue("@montoInteres", interesPorCuota);
                    cmdCuota.Parameters.AddWithValue("@montoTotal", montoCuota);
                    cmdCuota.ExecuteNonQuery();
                }

                transaction.Commit();
                return nuevoPrestamoId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Obtiene la lista general de préstamos con los datos básicos del cliente.
        /// </summary>
        public List<PrestamoResumenDto> ListarPrestamos()
        {
            var lista = new List<PrestamoResumenDto>();

            const string sql = @"
                SELECT
                    p.prestamo_id,
                    p.cliente_id,
                    CONCAT(c.nombres, ' ', c.apellidos) AS nombre_cliente,
                    c.numero_documento,
                    p.monto_capital,
                    p.tasa_interes,
                    p.cantidad_cuotas,
                    p.monto_cuota,
                    p.saldo_pendiente,
                    p.fecha_inicio,
                    p.estado
                FROM prestamos p
                INNER JOIN clientes c ON p.cliente_id = c.cliente_id
                ORDER BY p.prestamo_id DESC;";

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var cmd = new MySqlCommand(sql, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                lista.Add(new PrestamoResumenDto
                {
                    PrestamoId = reader.GetInt32("prestamo_id"),
                    ClienteId = reader.GetInt32("cliente_id"),
                    NombreCliente = reader.GetString("nombre_cliente"),
                    DocumentoCliente = reader.IsDBNull(reader.GetOrdinal("numero_documento"))
                        ? string.Empty
                        : reader.GetString("numero_documento"),
                    MontoCapital = reader.GetDecimal("monto_capital"),
                    TasaInteres = reader.GetDecimal("tasa_interes"),
                    CantidadCuotas = reader.GetInt32("cantidad_cuotas"),
                    MontoCuota = reader.GetDecimal("monto_cuota"),
                    SaldoPendiente = reader.GetDecimal("saldo_pendiente"),
                    FechaInicio = reader.GetDateTime("fecha_inicio"),
                    Estado = reader.GetString("estado")
                });
            }

            return lista;
        }

        /// <summary>
        /// Obtiene todas las cuotas de un préstamo específico.
        /// </summary>
        public List<CuotaDetalleDto> ObtenerCuotasPorPrestamo(int prestamoId)
        {
            var cuotas = new List<CuotaDetalleDto>();

            const string sql = @"
                SELECT
                    cuota_id, prestamo_id, numero_cuota, fecha_vencimiento,
                    monto_capital, monto_interes, monto_total, monto_pagado, estado
                FROM cuotas_prestamo
                WHERE prestamo_id = @prestamoId
                ORDER BY numero_cuota ASC;";

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var cmd = new MySqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@prestamoId", prestamoId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                cuotas.Add(new CuotaDetalleDto
                {
                    CuotaId = reader.GetInt32("cuota_id"),
                    PrestamoId = reader.GetInt32("prestamo_id"),
                    NumeroCuota = reader.GetInt32("numero_cuota"),
                    FechaVencimiento = reader.GetDateTime("fecha_vencimiento"),
                    MontoCapital = reader.GetDecimal("monto_capital"),
                    MontoInteres = reader.GetDecimal("monto_interes"),
                    MontoTotal = reader.GetDecimal("monto_total"),
                    MontoPagado = reader.GetDecimal("monto_pagado"),
                    Estado = reader.GetString("estado")
                });
            }

            return cuotas;
        }

        private static void ValidarSolicitud(CrearPrestamoRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request), "Los datos del préstamo son obligatorios.");

            if (request.ClienteId <= 0)
                throw new ArgumentException("Debe seleccionar un cliente válido.");

            if (request.MontoSolicitado <= 0)
                throw new ArgumentException("El monto del préstamo debe ser mayor que cero.");

            if (request.TasaInteresAnual < 0)
                throw new ArgumentException("La tasa de interés no puede ser negativa.");

            if (request.CantidadCuotas <= 0 || request.CantidadCuotas > 120)
                throw new ArgumentException("La cantidad de cuotas debe estar entre 1 y 120.");
        }
    }
}