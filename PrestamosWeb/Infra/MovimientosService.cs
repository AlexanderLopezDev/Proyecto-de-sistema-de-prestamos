using System;
using System.Collections.Generic;
using MySqlConnector;
using PrestamosWeb.Models;

namespace PrestamosWeb.Infra
{
    public class MovimientosService
    {
        private readonly string _connectionString;

        public MovimientosService(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Registra un movimiento (pago/abono), actualiza cuotas pendientes y rebaja el saldo del préstamo.
        /// </summary>
        public int RegistrarMovimiento(RegistrarMovimientoRequest request)
        {
            ValidarMovimiento(request);

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var transaction = connection.BeginTransaction();
            try
            {
                // 1. Consultar saldo actual y estado del préstamo
                decimal saldoActual;
                string estadoPrestamo;

                const string sqlConsultaPrestamo = @"
                    SELECT saldo_pendiente, estado
                    FROM prestamos
                    WHERE prestamo_id = @prestamoId
                    FOR UPDATE;";

                using (var cmdConsulta = new MySqlCommand(sqlConsultaPrestamo, connection, transaction))
                {
                    cmdConsulta.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    using var reader = cmdConsulta.ExecuteReader();
                    if (!reader.Read())
                    {
                        throw new InvalidOperationException("El préstamo indicado no existe.");
                    }

                    saldoActual = reader.GetDecimal("saldo_pendiente");
                    estadoPrestamo = reader.GetString("estado");
                }

                if (string.Equals(estadoPrestamo, "Pagado", StringComparison.OrdinalIgnoreCase) || saldoActual <= 0)
                {
                    throw new InvalidOperationException("Este préstamo ya no tiene saldo pendiente.");
                }

                if (request.MontoPagado > saldoActual)
                {
                    throw new InvalidOperationException(
                        $"El monto pagado ({request.MontoPagado:N2}) no puede superar el saldo pendiente ({saldoActual:N2}).");
                }

                // 2. Insertar el movimiento
                int nuevoMovimientoId;
                const string sqlInsertMov = @"
                    INSERT INTO movimientos_prestamo
                        (prestamo_id, cuota_id, monto_pagado, metodo_pago, fecha_movimiento, referencia, observaciones)
                    VALUES
                        (@prestamoId, @cuotaId, @montoPagado, @metodoPago, @fechaMovimiento, @referencia, @observaciones);
                    SELECT LAST_INSERT_ID();";

                using (var cmdInsert = new MySqlCommand(sqlInsertMov, connection, transaction))
                {
                    cmdInsert.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    cmdInsert.Parameters.AddWithValue("@cuotaId", (object?)request.CuotaId ?? DBNull.Value);
                    cmdInsert.Parameters.AddWithValue("@montoPagado", request.MontoPagado);
                    cmdInsert.Parameters.AddWithValue("@metodoPago", string.IsNullOrWhiteSpace(request.MetodoPago) ? "Efectivo" : request.MetodoPago.Trim());
                    cmdInsert.Parameters.AddWithValue("@fechaMovimiento", request.FechaMovimiento);
                    cmdInsert.Parameters.AddWithValue("@referencia", (object?)request.Referencia ?? DBNull.Value);
                    cmdInsert.Parameters.AddWithValue("@observaciones", (object?)request.Observaciones ?? DBNull.Value);

                    nuevoMovimientoId = Convert.ToInt32(cmdInsert.ExecuteScalar());
                }

                // 3. Aplicar el abono en orden a las cuotas no pagadas
                decimal restantePorAplicar = request.MontoPagado;

                var cuotasPendientes = new List<(int CuotaId, decimal MontoTotal, decimal MontoPagado)>();
                const string sqlCuotas = @"
                    SELECT cuota_id, monto_total, monto_pagado
                    FROM cuotas_prestamo
                    WHERE prestamo_id = @prestamoId AND estado <> 'Pagada'
                    ORDER BY numero_cuota ASC;";

                using (var cmdCuotas = new MySqlCommand(sqlCuotas, connection, transaction))
                {
                    cmdCuotas.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    using var readerCuotas = cmdCuotas.ExecuteReader();
                    while (readerCuotas.Read())
                    {
                        cuotasPendientes.Add((
                            readerCuotas.GetInt32("cuota_id"),
                            readerCuotas.GetDecimal("monto_total"),
                            readerCuotas.GetDecimal("monto_pagado")
                        ));
                    }
                }

                foreach (var cuota in cuotasPendientes)
                {
                    if (restantePorAplicar <= 0) break;

                    decimal pendienteCuota = cuota.MontoTotal - cuota.MontoPagado;
                    if (pendienteCuota <= 0) continue;

                    decimal abonoCuota = Math.Min(pendienteCuota, restantePorAplicar);
                    decimal nuevoPagadoCuota = cuota.MontoPagado + abonoCuota;
                    string nuevoEstadoCuota = (nuevoPagadoCuota >= cuota.MontoTotal) ? "Pagada" : "Parcial";

                    const string sqlUpdateCuota = @"
                        UPDATE cuotas_prestamo
                        SET monto_pagado = @montoPagado,
                            estado = @estado
                        WHERE cuota_id = @cuotaId;";

                    using var cmdUpdCuota = new MySqlCommand(sqlUpdateCuota, connection, transaction);
                    cmdUpdCuota.Parameters.AddWithValue("@montoPagado", nuevoPagadoCuota);
                    cmdUpdCuota.Parameters.AddWithValue("@estado", nuevoEstadoCuota);
                    cmdUpdCuota.Parameters.AddWithValue("@cuotaId", cuota.CuotaId);
                    cmdUpdCuota.ExecuteNonQuery();

                    restantePorAplicar -= abonoCuota;
                }

                // 4. Actualizar saldo pendiente y estado del préstamo
                decimal nuevoSaldo = Math.Round(saldoActual - request.MontoPagado, 2);
                string nuevoEstadoPrestamo = (nuevoSaldo <= 0) ? "Pagado" : "Activo";

                const string sqlUpdatePrestamo = @"
                    UPDATE prestamos
                    SET saldo_pendiente = @nuevoSaldo,
                        estado = @nuevoEstado
                    WHERE prestamo_id = @prestamoId;";

                using (var cmdUpdPrestamo = new MySqlCommand(sqlUpdatePrestamo, connection, transaction))
                {
                    cmdUpdPrestamo.Parameters.AddWithValue("@nuevoSaldo", nuevoSaldo);
                    cmdUpdPrestamo.Parameters.AddWithValue("@nuevoEstado", nuevoEstadoPrestamo);
                    cmdUpdPrestamo.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    cmdUpdPrestamo.ExecuteNonQuery();
                }

                transaction.Commit();
                return nuevoMovimientoId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Lista los movimientos registrados, opcionalmente filtrados por préstamo.
        /// </summary>
        public List<MovimientoResumenDto> ListarMovimientos(int? prestamoId = null)
        {
            var lista = new List<MovimientoResumenDto>();

            const string sql = @"
                SELECT
                    m.movimiento_id,
                    m.prestamo_id,
                    CONCAT(c.nombres, ' ', c.apellidos) AS nombre_cliente,
                    m.monto_pagado,
                    m.metodo_pago,
                    m.fecha_movimiento,
                    m.referencia,
                    m.observaciones
                FROM movimientos_prestamo m
                INNER JOIN prestamos p ON m.prestamo_id = p.prestamo_id
                INNER JOIN clientes c ON p.cliente_id = c.cliente_id
                WHERE (@prestamoId IS NULL OR m.prestamo_id = @prestamoId)
                ORDER BY m.movimiento_id DESC;";

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var cmd = new MySqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@prestamoId", (object?)prestamoId ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new MovimientoResumenDto
                {
                    MovimientoId = reader.GetInt32("movimiento_id"),
                    PrestamoId = reader.GetInt32("prestamo_id"),
                    NombreCliente = reader.GetString("nombre_cliente"),
                    MontoPagado = reader.GetDecimal("monto_pagado"),
                    MetodoPago = reader.GetString("metodo_pago"),
                    FechaMovimiento = reader.GetDateTime("fecha_movimiento"),
                    Referencia = reader.IsDBNull(reader.GetOrdinal("referencia")) ? null : reader.GetString("referencia"),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones")
                });
            }

            return lista;
        }

        private static void ValidarMovimiento(RegistrarMovimientoRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request), "Los datos del movimiento son obligatorios.");

            if (request.PrestamoId <= 0)
                throw new ArgumentException("Debe seleccionar un préstamo válido.");

            if (request.MontoPagado <= 0)
                throw new ArgumentException("El monto a pagar debe ser mayor que cero.");
        }
    }
}