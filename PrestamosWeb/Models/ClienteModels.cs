namespace PrestamosWeb.Models;

public class CatalogoItem
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class TelefonoVM
{
    public string Tipo { get; set; } = "Celular";
    public string Numero { get; set; } = "";
    public bool Principal { get; set; }
}

public class LaboralVM
{
    public string Empresa { get; set; } = "";
    public string CargoOcupacion { get; set; } = "";
    public string TiempoLaborando { get; set; } = "";
    public string Sueldo { get; set; } = "";
    public string TelefonoEmpresa { get; set; } = "";
    public string DireccionEmpresa { get; set; } = "";
}

public class GaranteVM
{
    public string NumeroDocumento { get; set; } = "";
    public string TipoDocumentoId { get; set; } = "";
    public string NacionalidadId { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Direccion { get; set; } = "";
}

public class FamiliarVM
{
    public string Tipo { get; set; } = "Cercano";
    public string Nombre { get; set; } = "";
    public string Parentesco { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Direccion { get; set; } = "";
}

public class ReferenciaVM
{
    public string Nombre { get; set; } = "";
    public string Telefono { get; set; } = "";
}

public class ClienteVM
{
    public int? Id { get; set; }
    public string TipoDocumentoId { get; set; } = "";
    public string NacionalidadId { get; set; } = "";
    public string NumeroDocumento { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string FechaNacimiento { get; set; } = "";
    public string EstadoCivil { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string ReferenciaDireccion { get; set; } = "";
    public string LimiteCredito { get; set; } = "";
    public string Clasificacion { get; set; } = "";
    public string Estado { get; set; } = "Activo";

    public List<TelefonoVM> Telefonos { get; set; } = new() { new TelefonoVM { Principal = true } };
    public LaboralVM Laboral { get; set; } = new();
    public GaranteVM Garante { get; set; } = new();
    public List<FamiliarVM> Familiares { get; set; } = new();
    public List<ReferenciaVM> Referencias { get; set; } = new();
}

public class CatalogosVM
{
    public List<CatalogoItem> TiposDocumento { get; set; } = new();
    public List<CatalogoItem> Nacionalidades { get; set; } = new();
}

public class ClienteFormVM
{
    public ClienteVM Cliente { get; set; } = new();
    public CatalogosVM Catalogos { get; set; } = new();
    public string? Error { get; set; }
    public string? Mensaje { get; set; }
}

public class ClienteListaItemVM
{
    public int Id { get; set; }
    public string NumeroDocumento { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Correo { get; set; } = "";
    public string LimiteCredito { get; set; } = "";
    public string Clasificacion { get; set; } = "";
    public string Estado { get; set; } = "";
}

public class ConsultaClientesVM
{
    public List<ClienteListaItemVM> Clientes { get; set; } = new();
    public string Filtro { get; set; } = "";
    public string? Error { get; set; }
}
