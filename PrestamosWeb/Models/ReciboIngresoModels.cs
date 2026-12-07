using System;
using System.Collections.Generic;

namespace PrestamosWeb.Models
{
    public class RegistrarReciboRequest
    {
        public int PrestamoId { get; set; }
        /// <summary>
        /// Valores permitidos: "normal", "abono_capital", "solo_mora"
        /// </summary>
        public string TipoPago { get; set; } = "normal";
        public decimal MontoRecibido { get; set; }
        /// <summary>
        /// "POS80" o "A4"
        /// </summary>
        public string FormatoImpreso { get; set; } = "POS80";
        public string UsuarioCreacion { get; set; } = "admin";
    }

    public class ReciboDetalleItemDto
    {
        public int CuotaId { get; set; }
        public int NumeroCuota { get; set; }
        public decimal SeguroAplicado { get; set; }
        public decimal MoraAplicada { get; set; }
        public decimal InteresAplicado { get; set; }
        public decimal CapitalAplicado { get; set; }
    }

    public class ReciboIngresoResumenDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public int PrestamoId { get; set; }
        public string NumeroPrestamo { get; set; } = string.Empty;
        public string NombreCliente { get; set; } = string.Empty;
        public string CorreoCliente { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string TipoPago { get; set; } = string.Empty;
        public decimal MontoRecibido { get; set; }
        public decimal TotalMora { get; set; }
        public decimal TotalInteres { get; set; }
        public decimal TotalSeguro { get; set; }
        public decimal TotalCapital { get; set; }
        public decimal BalancePosterior { get; set; }
        public string FormatoImpreso { get; set; } = "POS80";
        public string Estado { get; set; } = "Activo";
        public string UsuarioCreacion { get; set; } = string.Empty;
        public List<ReciboDetalleItemDto> Detalles { get; set; } = new();
    }
}