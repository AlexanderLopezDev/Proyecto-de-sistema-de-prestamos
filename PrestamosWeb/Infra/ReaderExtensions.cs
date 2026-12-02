using System.Globalization;

namespace PrestamosWeb.Infra;

public static class ReaderExtensions
{
    public static bool EsNulo(this object valor) => valor == DBNull.Value || valor == null;

    public static string ATexto(this object valor) => valor.EsNulo() ? "" : valor.ToString() ?? "";

    public static int AEntero(this object valor) => valor.EsNulo() ? 0 : Convert.ToInt32(valor.ToString(), CultureInfo.InvariantCulture);

    public static int? AEnteroONulo(this object valor) => valor.EsNulo() ? null : Convert.ToInt32(valor.ToString(), CultureInfo.InvariantCulture);

    public static decimal ADecimal(this object valor) => valor.EsNulo() ? 0 : decimal.Parse(valor.ToString()!, CultureInfo.InvariantCulture);

    public static bool ABooleano(this object valor) => !valor.EsNulo() && valor.ToString() == "1";

    public static DateTime? AFechaONula(this object valor) => valor.EsNulo() ? null : DateTime.Parse(valor.ToString()!, CultureInfo.InvariantCulture);
}
