using System;
using System.Collections.Generic;

namespace PrestamosWeb.Models
{
    public class CrearPrestamoRequest
    {
        public int ClienteId { get; set; }
        public int TipoPrestamoId { get; set; }
        public int PlazoId { get; set; }
        public decimal MontoSolicitado { get; set; }
        public decimal TasaInteresAnual { get; set; }
        public int CantidadCuotas { get; set; }
        public DateTime FechaInicio { get; set; } = DateTime.Today;
        public string? Observaciones { get; set; }
    }

    public class PrestamoResumenDto
    {
        public int PrestamoId { get; set; }
        public int ClienteId { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public string DocumentoCliente { get; set; } = string.Empty;
        public decimal MontoCapital { get; set; }
        public decimal TasaInteres { get; set; }
        public int CantidadCuotas { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal SaldoPendiente { get; set; }
        public DateTime FechaInicio { get; set; }
        public string Estado { get; set; } = "Activo";
    }

    public class CuotaDetalleDto
    {
        public int CuotaId { get; set; }
        public int PrestamoId { get; set; }
        public int NumeroCuota { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal MontoCapital { get; set; }
        public decimal MontoInteres { get; set; }
        public decimal MontoTotal { get; set; }
        public decimal MontoPagado { get; set; }
        public string Estado { get; set; } = "Pendiente";
    }
}