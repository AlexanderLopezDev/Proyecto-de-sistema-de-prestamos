using System;
using System.Collections.Generic;
using MySqlConnector;
using PrestamosWeb.Models;

namespace PrestamosWeb.Infra
{
    public class RecibosIngresoService
    {
        private readonly string _connectionString;

        public RecibosIngresoService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int RegistrarRecibo(RegistrarReciboRequest request)
        {
            ValidarSolicitud(request);

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var transaction = connection.BeginTransaction();
            try
            {
                // 1. Bloquear y leer cabecera del préstamo
                decimal capitalPendiente;
                decimal tasaMensual;
                int tipoPlazoId;
                int tipoAmortizacionId;
                string estadoPrestamo;

                const string sqlPrestamo = @"
                    SELECT capital_pendiente, tasa, tipo_plazo_id, tipo_amortizacion_id, estado
                    FROM prestamos
                    WHERE id = @prestamoId
                    FOR UPDATE;";

                using (var cmdP = new MySqlCommand(sqlPrestamo, connection, transaction))
                {
                    cmdP.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    using var r = cmdP.ExecuteReader();
                    if (!r.Read())
                        throw new InvalidOperationException("El préstamo seleccionado no existe.");

                    capitalPendiente = r.GetDecimal("capital_pendiente");
                    tasaMensual = r.GetDecimal("tasa");
                    tipoPlazoId = r.GetInt32("tipo_plazo_id");
                    tipoAmortizacionId = r.GetInt32("tipo_amortizacion_id");
                    estadoPrestamo = r.GetString("estado");
                }

                if (!string.Equals(estadoPrestamo, "Activo", StringComparison.OrdinalIgnoreCase) || capitalPendiente <= 0)
                    throw new InvalidOperationException("El préstamo no está activo o ya fue saldado.");

                // 2. Leer cuotas pendientes ordenadas por numero_cuota
                var cuotas = new List<CuotaInterna>();
                const string sqlCuotas = @"
                    SELECT id, numero_cuota, fecha_pago, capital, interes, seguro, mora_acumulada,
                           valor_cuota, capital_pagado, interes_pagado, seguro_pagado, mora_pagada, estado
                    FROM prestamos_cuotas
                    WHERE prestamo_id = @prestamoId AND estado <> 'Pagada'
                    ORDER BY numero_cuota ASC
                    FOR UPDATE;";

                using (var cmdC = new MySqlCommand(sqlCuotas, connection, transaction))
                {
                    cmdC.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    using var rc = cmdC.ExecuteReader();
                    while (rc.Read())
                    {
                        cuotas.Add(new CuotaInterna
                        {
                            Id = rc.GetInt32("id"),
                            NumeroCuota = rc.GetInt32("numero_cuota"),
                            FechaPago = rc.GetDateTime("fecha_pago"),
                            Capital = rc.GetDecimal("capital"),
                            Interes = rc.GetDecimal("interes"),
                            Seguro = rc.GetDecimal("seguro"),
                            MoraAcumulada = rc.GetDecimal("mora_acumulada"),
                            ValorCuota = rc.GetDecimal("valor_cuota"),
                            CapitalPagado = rc.GetDecimal("capital_pagado"),
                            InteresPagado = rc.GetDecimal("interes_pagado"),
                            SeguroPagado = rc.GetDecimal("seguro_pagado"),
                            MoraPagada = rc.GetDecimal("mora_pagada"),
                            Estado = rc.GetString("estado")
                        });
                    }
                }

                decimal totalSeguro = 0m, totalMora = 0m, totalInteres = 0m, totalCapital = 0m;
                var detalles = new List<ReciboDetalleItemDto>();
                decimal restante = request.MontoRecibido;

                // 3. Procesar según tipo_pago
                if (request.TipoPago == "normal")
                {
                    foreach (var c in cuotas)
                    {
                        if (restante <= 0) break;

                        // Orden estricto: seguro -> mora -> interés -> capital
                        decimal pendSeguro = Math.Max(0, c.Seguro - c.SeguroPagado);
                        decimal apSeguro = Math.Min(pendSeguro, restante);
                        restante -= apSeguro;

                        decimal pendMora = Math.Max(0, c.MoraAcumulada - c.MoraPagada);
                        decimal apMora = Math.Min(pendMora, restante);
                        restante -= apMora;

                        decimal pendInteres = Math.Max(0, c.Interes - c.InteresPagado);
                        decimal apInteres = Math.Min(pendInteres, restante);
                        restante -= apInteres;

                        decimal pendCapital = Math.Max(0, c.Capital - c.CapitalPagado);
                        decimal apCapital = Math.Min(pendCapital, restante);
                        restante -= apCapital;

                        if (apSeguro + apMora + apInteres + apCapital > 0)
                        {
                            c.SeguroPagado += apSeguro;
                            c.MoraPagada += apMora;
                            c.InteresPagado += apInteres;
                            c.CapitalPagado += apCapital;

                            bool pagadaCompleta =
                                c.SeguroPagado >= c.Seguro &&
                                c.MoraPagada >= c.MoraAcumulada &&
                                c.InteresPagado >= c.Interes &&
                                c.CapitalPagado >= c.Capital;

                            string nuevoEstado = pagadaCompleta
                                ? "Pagada"
                                : (c.FechaPago.Date < DateTime.Today ? "Vencida" : "Parcial");

                            ActualizarCuota(connection, transaction, c, nuevoEstado);

                            totalSeguro += apSeguro;
                            totalMora += apMora;
                            totalInteres += apInteres;
                            totalCapital += apCapital;

                            detalles.Add(new ReciboDetalleItemDto
                            {
                                CuotaId = c.Id,
                                NumeroCuota = c.NumeroCuota,
                                SeguroAplicado = apSeguro,
                                MoraAplicada = apMora,
                                InteresAplicado = apInteres,
                                CapitalAplicado = apCapital
                            });
                        }
                    }

                    if (restante > 0)
                        throw new InvalidOperationException("El monto recibido supera el total exigible de las cuotas pendientes.");
                }
                else if (request.TipoPago == "solo_mora")
                {
                    foreach (var c in cuotas)
                    {
                        if (restante <= 0) break;

                        decimal pendMora = Math.Max(0, c.MoraAcumulada - c.MoraPagada);
                        if (pendMora <= 0) continue;

                        decimal apMora = Math.Min(pendMora, restante);
                        restante -= apMora;
                        c.MoraPagada += apMora;

                        bool pagadaCompleta =
                            c.SeguroPagado >= c.Seguro &&
                            c.MoraPagada >= c.MoraAcumulada &&
                            c.InteresPagado >= c.Interes &&
                            c.CapitalPagado >= c.Capital;

                        string nuevoEstado = pagadaCompleta
                            ? "Pagada"
                            : (c.FechaPago.Date < DateTime.Today ? "Vencida" : "Parcial");

                        ActualizarCuota(connection, transaction, c, nuevoEstado);
                        totalMora += apMora;

                        detalles.Add(new ReciboDetalleItemDto
                        {
                            CuotaId = c.Id,
                            NumeroCuota = c.NumeroCuota,
                            MoraAplicada = apMora
                        });
                    }

                    if (totalMora <= 0)
                        throw new InvalidOperationException("Este préstamo no tiene mora pendiente para cobrar.");

                    if (restante > 0)
                        throw new InvalidOperationException("El monto recibido supera la mora total acumulada.");
                }
                else if (request.TipoPago == "abono_capital")
                {
                    // Validar que no exista mora pendiente sin saldar
                    decimal moraPendienteTotal = 0m;
                    foreach (var c in cuotas)
                        moraPendienteTotal += Math.Max(0, c.MoraAcumulada - c.MoraPagada);

                    if (moraPendienteTotal > 0)
                        throw new InvalidOperationException("No se puede aplicar abono a capital mientras exista mora pendiente sin saldar.");

                    if (request.MontoRecibido > capitalPendiente)
                        throw new InvalidOperationException($"El abono ({request.MontoRecibido:N2}) no puede superar el capital pendiente ({capitalPendiente:N2}).");

                    totalCapital = request.MontoRecibido;
                    decimal nuevoCapitalPendiente = Math.Round(capitalPendiente - totalCapital, 2);

                    // Cuotas futuras no vencidas (las vencidas no se recalculan)
                    var futuras = cuotas.FindAll(c => c.FechaPago.Date >= DateTime.Today && c.CapitalPagado == 0);
                    if (futuras.Count > 0 && nuevoCapitalPendiente > 0)
                    {
                        decimal tasaPeriodo = ObtenerTasaPeriodo(tasaMensual, tipoPlazoId);
                        int nPrima = futuras.Count;
                        decimal balanceSimulado = nuevoCapitalPendiente;

                        // tipoAmortizacionId: 1 = Absoluto, 2 = Insoluto, 3 = Fijo
                        decimal cuotaInsoluta = 0m;
                        if (tipoAmortizacionId == 2 && tasaPeriodo > 0)
                        {
                            double iDouble = (double)tasaPeriodo;
                            double factor = iDouble / (1.0 - Math.Pow(1.0 + iDouble, -nPrima));
                            cuotaInsoluta = Math.Round(nuevoCapitalPendiente * (decimal)factor, 2);
                        }

                        for (int idx = 0; idx < futuras.Count; idx++)
                        {
                            var cf = futuras[idx];
                            bool esUltima = (idx == futuras.Count - 1);

                            decimal nuevoCapCuota;
                            decimal nuevoIntCuota;

                            if (tipoAmortizacionId == 2) // Saldo insoluto
                            {
                                nuevoIntCuota = Math.Round(balanceSimulado * tasaPeriodo, 2);
                                nuevoCapCuota = esUltima
                                    ? balanceSimulado
                                    : Math.Round(cuotaInsoluta - nuevoIntCuota, 2);
                            }
                            else // Saldo absoluto (1) o Fijo (3)
                            {
                                nuevoCapCuota = esUltima
                                    ? balanceSimulado
                                    : Math.Round(nuevoCapitalPendiente / nPrima, 2);
                                nuevoIntCuota = Math.Round(nuevoCapitalPendiente * tasaPeriodo, 2);
                            }

                            balanceSimulado = Math.Round(balanceSimulado - nuevoCapCuota, 2);
                            decimal nuevoValorCuota = Math.Round(nuevoCapCuota + nuevoIntCuota + cf.Seguro, 2);

                            const string sqlRecalc = @"
                                UPDATE prestamos_cuotas
                                SET capital = @capital,
                                    interes = @interes,
                                    valor_cuota = @valorCuota,
                                    balance = @balance
                                WHERE id = @id;";

                            using var cmdR = new MySqlCommand(sqlRecalc, connection, transaction);
                            cmdR.Parameters.AddWithValue("@capital", nuevoCapCuota);
                            cmdR.Parameters.AddWithValue("@interes", nuevoIntCuota);
                            cmdR.Parameters.AddWithValue("@valorCuota", nuevoValorCuota);
                            cmdR.Parameters.AddWithValue("@balance", Math.Max(0, balanceSimulado));
                            cmdR.Parameters.AddWithValue("@id", cf.Id);
                            cmdR.ExecuteNonQuery();
                        }
                    }

                    // Registrar detalle vinculado a la primera cuota pendiente como referencia del recibo
                    if (cuotas.Count > 0)
                    {
                        detalles.Add(new ReciboDetalleItemDto
                        {
                            CuotaId = cuotas[0].Id,
                            NumeroCuota = cuotas[0].NumeroCuota,
                            CapitalAplicado = totalCapital
                        });
                    }
                }

                // 4. Actualizar capital_pendiente y estado en prestamos
                decimal balancePosterior = Math.Max(0, Math.Round(capitalPendiente - totalCapital, 2));
                string nuevoEstadoPrestamo = (balancePosterior <= 0) ? "Saldado" : "Activo";

                const string sqlUpdPrestamo = @"
                    UPDATE prestamos
                    SET capital_pendiente = @balancePosterior,
                        estado = @estado
                    WHERE id = @prestamoId;";

                using (var cmdUp = new MySqlCommand(sqlUpdPrestamo, connection, transaction))
                {
                    cmdUp.Parameters.AddWithValue("@balancePosterior", balancePosterior);
                    cmdUp.Parameters.AddWithValue("@estado", nuevoEstadoPrestamo);
                    cmdUp.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    cmdUp.ExecuteNonQuery();
                }

                // 5. Insertar cabecera en recibos_ingreso con auditoría
                string numeroRecibo = $"REC-{DateTime.Now:yyyyMMddHHmmss}";
                int reciboId;

                const string sqlInsertRecibo = @"
                    INSERT INTO recibos_ingreso
                        (numero, prestamo_id, fecha, tipo_pago, monto_recibido,
                         total_mora, total_interes, total_seguro, total_capital,
                         balance_posterior, formato_impreso, estado, usuario_creacion, fecha_creacion)
                    VALUES
                        (@numero, @prestamoId, NOW(), @tipoPago, @montoRecibido,
                         @totalMora, @totalInteres, @totalSeguro, @totalCapital,
                         @balancePosterior, @formatoImpreso, 'Activo', @usuario, NOW());
                    SELECT LAST_INSERT_ID();";

                using (var cmdRec = new MySqlCommand(sqlInsertRecibo, connection, transaction))
                {
                    cmdRec.Parameters.AddWithValue("@numero", numeroRecibo);
                    cmdRec.Parameters.AddWithValue("@prestamoId", request.PrestamoId);
                    cmdRec.Parameters.AddWithValue("@tipoPago", request.TipoPago);
                    cmdRec.Parameters.AddWithValue("@montoRecibido", request.MontoRecibido);
                    cmdRec.Parameters.AddWithValue("@totalMora", totalMora);
                    cmdRec.Parameters.AddWithValue("@totalInteres", totalInteres);
                    cmdRec.Parameters.AddWithValue("@totalSeguro", totalSeguro);
                    cmdRec.Parameters.AddWithValue("@totalCapital", totalCapital);
                    cmdRec.Parameters.AddWithValue("@balancePosterior", balancePosterior);
                    cmdRec.Parameters.AddWithValue("@formatoImpreso", request.FormatoImpreso);
                    cmdRec.Parameters.AddWithValue("@usuario", string.IsNullOrWhiteSpace(request.UsuarioCreacion) ? "admin" : request.UsuarioCreacion);

                    reciboId = Convert.ToInt32(cmdRec.ExecuteScalar());
                }

                // 6. Insertar desglose por cuota en recibos_ingreso_detalle
                const string sqlDet = @"
                    INSERT INTO recibos_ingreso_detalle
                        (recibo_id, cuota_id, mora_aplicada, interes_aplicado, seguro_aplicado, capital_aplicado)
                    VALUES
                        (@reciboId, @cuotaId, @mora, @interes, @seguro, @capital);";

                foreach (var d in detalles)
                {
                    using var cmdD = new MySqlCommand(sqlDet, connection, transaction);
                    cmdD.Parameters.AddWithValue("@reciboId", reciboId);
                    cmdD.Parameters.AddWithValue("@cuotaId", d.CuotaId);
                    cmdD.Parameters.AddWithValue("@mora", d.MoraAplicada);
                    cmdD.Parameters.AddWithValue("@interes", d.InteresAplicado);
                    cmdD.Parameters.AddWithValue("@seguro", d.SeguroAplicado);
                    cmdD.Parameters.AddWithValue("@capital", d.CapitalAplicado);
                    cmdD.ExecuteNonQuery();
                }

                transaction.Commit();
                return reciboId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<ReciboIngresoResumenDto> ListarRecibos(int? prestamoId = null)
        {
            var lista = new List<ReciboIngresoResumenDto>();

            const string sql = @"
                SELECT r.id, r.numero, r.prestamo_id, p.numero AS numero_prestamo,
                       CONCAT(c.nombres, ' ', c.apellidos) AS nombre_cliente,
                       c.correo, r.fecha, r.tipo_pago, r.monto_recibido,
                       r.total_mora, r.total_interes, r.total_seguro, r.total_capital,
                       r.balance_posterior, r.formato_impreso, r.estado, r.usuario_creacion
                FROM recibos_ingreso r
                INNER JOIN prestamos p ON r.prestamo_id = p.id
                INNER JOIN clientes c ON p.cliente_id = c.id
                WHERE (@prestamoId IS NULL OR r.prestamo_id = @prestamoId)
                ORDER BY r.id DESC;";

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using var cmd = new MySqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@prestamoId", (object?)prestamoId ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(MapearRecibo(reader));
            }

            return lista;
        }

        public ReciboIngresoResumenDto? ObtenerReciboPorId(int id)
        {
            ReciboIngresoResumenDto? recibo = null;

            const string sql = @"
                SELECT r.id, r.numero, r.prestamo_id, p.numero AS numero_prestamo,
                       CONCAT(c.nombres, ' ', c.apellidos) AS nombre_cliente,
                       c.correo, r.fecha, r.tipo_pago, r.monto_recibido,
                       r.total_mora, r.total_interes, r.total_seguro, r.total_capital,
                       r.balance_posterior, r.formato_impreso, r.estado, r.usuario_creacion
                FROM recibos_ingreso r
                INNER JOIN prestamos p ON r.prestamo_id = p.id
                INNER JOIN clientes c ON p.cliente_id = c.id
                WHERE r.id = @id;";

            using var connection = new MySqlConnection(_connectionString);
            connection.Open();

            using (var cmd = new MySqlCommand(sql, connection))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    recibo = MapearRecibo(reader);
                }
            }

            if (recibo != null)
            {
                const string sqlDet = @"
                    SELECT d.cuota_id, pc.numero_cuota, d.seguro_aplicado,
                           d.mora_aplicada, d.interes_aplicado, d.capital_aplicado
                    FROM recibos_ingreso_detalle d
                    INNER JOIN prestamos_cuotas pc ON d.cuota_id = pc.id
                    WHERE d.recibo_id = @reciboId
                    ORDER BY pc.numero_cuota ASC;";

                using var cmdDet = new MySqlCommand(sqlDet, connection);
                cmdDet.Parameters.AddWithValue("@reciboId", id);
                using var rDet = cmdDet.ExecuteReader();
                while (rDet.Read())
                {
                    recibo.Detalles.Add(new ReciboDetalleItemDto
                    {
                        CuotaId = rDet.GetInt32("cuota_id"),
                        NumeroCuota = rDet.GetInt32("numero_cuota"),
                        SeguroAplicado = rDet.GetDecimal("seguro_aplicado"),
                        MoraAplicada = rDet.GetDecimal("mora_aplicada"),
                        InteresAplicado = rDet.GetDecimal("interes_aplicado"),
                        CapitalAplicado = rDet.GetDecimal("capital_aplicado")
                    });
                }
            }

            return recibo;
        }

        private static ReciboIngresoResumenDto MapearRecibo(MySqlDataReader reader)
        {
            return new ReciboIngresoResumenDto
            {
                Id = reader.GetInt32("id"),
                Numero = reader.GetString("numero"),
                PrestamoId = reader.GetInt32("prestamo_id"),
                NumeroPrestamo = reader.IsDBNull(reader.GetOrdinal("numero_prestamo")) ? $"P-{reader.GetInt32("prestamo_id")}" : reader.GetString("numero_prestamo"),
                NombreCliente = reader.GetString("nombre_cliente"),
                CorreoCliente = reader.IsDBNull(reader.GetOrdinal("correo")) ? string.Empty : reader.GetString("correo"),
                Fecha = reader.GetDateTime("fecha"),
                TipoPago = reader.GetString("tipo_pago"),
                MontoRecibido = reader.GetDecimal("monto_recibido"),
                TotalMora = reader.GetDecimal("total_mora"),
                TotalInteres = reader.GetDecimal("total_interes"),
                TotalSeguro = reader.GetDecimal("total_seguro"),
                TotalCapital = reader.GetDecimal("total_capital"),
                BalancePosterior = reader.GetDecimal("balance_posterior"),
                FormatoImpreso = reader.GetString("formato_impreso"),
                Estado = reader.GetString("estado"),
                UsuarioCreacion = reader.IsDBNull(reader.GetOrdinal("usuario_creacion")) ? "admin" : reader.GetString("usuario_creacion")
            };
        }

        private static void ActualizarCuota(MySqlConnection connection, MySqlTransaction transaction, CuotaInterna c, string estado)
        {
            const string sql = @"
                UPDATE prestamos_cuotas
                SET seguro_pagado = @seguroPagado,
                    mora_pagada = @moraPagada,
                    interes_pagado = @interesPagado,
                    capital_pagado = @capitalPagado,
                    estado = @estado
                WHERE id = @id;";

            using var cmd = new MySqlCommand(sql, connection, transaction);
            cmd.Parameters.AddWithValue("@seguroPagado", c.SeguroPagado);
            cmd.Parameters.AddWithValue("@moraPagada", c.MoraPagada);
            cmd.Parameters.AddWithValue("@interesPagado", c.InteresPagado);
            cmd.Parameters.AddWithValue("@capitalPagado", c.CapitalPagado);
            cmd.Parameters.AddWithValue("@estado", estado);
            cmd.Parameters.AddWithValue("@id", c.Id);
            cmd.ExecuteNonQuery();
        }

        private static decimal ObtenerTasaPeriodo(decimal tasaMensualPorcentaje, int tipoPlazoId)
        {
            // i = (tasa / 100) * (dias_periodo / 30)
            decimal dias = tipoPlazoId switch
            {
                1 => 1m,    // Diario
                2 => 2m,    // Interdiario
                3 => 7m,    // Semanal
                4 => 14m,   // Intersemanal
                5 => 15m,   // Quincenal
                6 => 30m,   // Mensual
                7 => 90m,   // Trimestral
                8 => 180m,  // Semestral
                9 => 360m,  // Anual
                _ => 30m
            };
            return (tasaMensualPorcentaje / 100m) * (dias / 30m);
        }

        private static void ValidarSolicitud(RegistrarReciboRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.PrestamoId <= 0)
                throw new ArgumentException("Debe seleccionar un préstamo válido.");

            if (request.MontoRecibido <= 0)
                throw new ArgumentException("El monto recibido debe ser mayor que cero.");

            if (request.TipoPago != "normal" && request.TipoPago != "abono_capital" && request.TipoPago != "solo_mora")
                throw new ArgumentException("Tipo de pago inválido. Use: normal, abono_capital o solo_mora.");

            if (request.FormatoImpreso != "POS80" && request.FormatoImpreso != "A4")
                request.FormatoImpreso = "POS80";
        }

        private class CuotaInterna
        {
            public int Id { get; set; }
            public int NumeroCuota { get; set; }
            public DateTime FechaPago { get; set; }
            public decimal Capital { get; set; }
            public decimal Interes { get; set; }
            public decimal Seguro { get; set; }
            public decimal MoraAcumulada { get; set; }
            public decimal ValorCuota { get; set; }
            public decimal CapitalPagado { get; set; }
            public decimal InteresPagado { get; set; }
            public decimal SeguroPagado { get; set; }
            public decimal MoraPagada { get; set; }
            public string Estado { get; set; } = "Pendiente";
        }
    }
}