using System;

namespace PrestamosWeb.Models
{
    public class RegistrarMovimientoRequest
    {
        public int PrestamoId { get; set; }
        public int? CuotaId { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPago { get; set; } = "Efectivo";
        public DateTime FechaMovimiento { get; set; } = DateTime.Today;
        public string? Referencia { get; set; }
        public string? Observaciones { get; set; }
    }

    public class MovimientoResumenDto
    {
        public int MovimientoId { get; set; }
        public int PrestamoId { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public decimal MontoPagado { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public DateTime FechaMovimiento { get; set; }
        public string? Referencia { get; set; }
        public string? Observaciones { get; set; }
    }
}