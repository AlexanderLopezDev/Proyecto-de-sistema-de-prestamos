using System.Globalization;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using PrestamosWeb.Infra;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers;

public class ClientesController : BaseController
{


    private CatalogosVM CargarCatalogos(MySqlConnection conn)
    {
        var cat = new CatalogosVM();

        var cmd1 = conn.CreateCommand();
        cmd1.CommandText = "SELECT id, nombre FROM tipos_documento ORDER BY nombre";
        using (var r = cmd1.ExecuteReader())
        {
            while (r.Read())
                cat.TiposDocumento.Add(new CatalogoItem { Id = r["id"].AEntero(), Nombre = r["nombre"].ATexto() });
        }

        var cmd2 = conn.CreateCommand();
        cmd2.CommandText = "SELECT id, nombre FROM nacionalidades ORDER BY nombre";
        using (var r = cmd2.ExecuteReader())
        {
            while (r.Read())
                cat.Nacionalidades.Add(new CatalogoItem { Id = r["id"].AEntero(), Nombre = r["nombre"].ATexto() });
        }

        return cat;
    }

    private ClienteVM ClienteVacio()
    {
        return new ClienteVM();
    }

    private ClienteVM? CargarClienteCompleto(MySqlConnection conn, int id)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM clientes WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);

        string tipoDocumentoId = "", nacionalidadId = "", numeroDocumento = "", nombres = "", apellidos = "",
            fechaNacimiento = "", estadoCivil = "", correo = "", direccion = "", referenciaDireccion = "",
            limiteCredito = "", clasificacion = "", estado = "Activo";

        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) return null;
            tipoDocumentoId = r["tipo_documento_id"].ATexto();
            nacionalidadId = r["nacionalidad_id"].ATexto();
            numeroDocumento = r["numero_documento"].ATexto();
            nombres = r["nombres"].ATexto();
            apellidos = r["apellidos"].ATexto();
            fechaNacimiento = r["fecha_nacimiento"].ATexto();
            estadoCivil = r["estado_civil"].ATexto();
            correo = r["correo"].ATexto();
            direccion = r["direccion"].ATexto();
            referenciaDireccion = r["referencia_direccion"].ATexto();
            limiteCredito = r["limite_credito"].ATexto();
            clasificacion = r["clasificacion"].ATexto();
            estado = r["estado"].ATexto();
        }

        var telefonos = new List<TelefonoVM>();
        var cmdTel = conn.CreateCommand();
        cmdTel.CommandText = "SELECT tipo, numero, principal FROM clientes_telefonos WHERE cliente_id = @clienteId";
        cmdTel.Parameters.AddWithValue("@clienteId", id);
        using (var r = cmdTel.ExecuteReader())
        {
            while (r.Read())
                telefonos.Add(new TelefonoVM { Tipo = r["tipo"].ATexto(), Numero = r["numero"].ATexto(), Principal = r["principal"].ABooleano() });
        }
        if (telefonos.Count == 0) telefonos.Add(new TelefonoVM { Principal = true });

        var laboral = new LaboralVM();
        var cmdLab = conn.CreateCommand();
        cmdLab.CommandText = "SELECT empresa, cargo_ocupacion, tiempo_laborando, sueldo, telefono_empresa, direccion_empresa FROM clientes_laborales WHERE cliente_id = @clienteId";
        cmdLab.Parameters.AddWithValue("@clienteId", id);
        using (var r = cmdLab.ExecuteReader())
        {
            if (r.Read())
            {
                laboral.Empresa = r["empresa"].ATexto();
                laboral.CargoOcupacion = r["cargo_ocupacion"].ATexto();
                laboral.TiempoLaborando = r["tiempo_laborando"].ATexto();
                laboral.Sueldo = r["sueldo"].ATexto();
                laboral.TelefonoEmpresa = r["telefono_empresa"].ATexto();
                laboral.DireccionEmpresa = r["direccion_empresa"].ATexto();
            }
        }

        var familiares = new List<FamiliarVM>();
        var cmdFam = conn.CreateCommand();
        cmdFam.CommandText = "SELECT tipo, nombre, parentesco, telefono, direccion FROM clientes_familiares WHERE cliente_id = @clienteId";
        cmdFam.Parameters.AddWithValue("@clienteId", id);
        using (var r = cmdFam.ExecuteReader())
        {
            while (r.Read())
                familiares.Add(new FamiliarVM
                {
                    Tipo = r["tipo"].ATexto(),
                    Nombre = r["nombre"].ATexto(),
                    Parentesco = r["parentesco"].ATexto(),
                    Telefono = r["telefono"].ATexto(),
                    Direccion = r["direccion"].ATexto()
                });
        }

        var referencias = new List<ReferenciaVM>();
        var cmdRef = conn.CreateCommand();
        cmdRef.CommandText = "SELECT nombre, telefono FROM clientes_referencias WHERE cliente_id = @clienteId";
        cmdRef.Parameters.AddWithValue("@clienteId", id);
        using (var r = cmdRef.ExecuteReader())
        {
            while (r.Read())
                referencias.Add(new ReferenciaVM { Nombre = r["nombre"].ATexto(), Telefono = r["telefono"].ATexto() });
        }

    var garante = new GaranteVM();
        var cmdGar = conn.CreateCommand();
        cmdGar.CommandText = @"SELECT g.id, g.numero_documento, g.tipo_documento_id, g.nacionalidad_id, g.nombres, g.apellidos, g.direccion
                                FROM clientes_garantes cg
                                JOIN clientes g ON g.id = cg.garante_id
                                WHERE cg.cliente_id = @clienteId
                                LIMIT 1";
        cmdGar.Parameters.AddWithValue("@clienteId", id);
        int? idGarante = null;
        using (var r = cmdGar.ExecuteReader())
        {
            if (r.Read())
            {
                idGarante = r["id"].AEntero();
                garante.NumeroDocumento = r["numero_documento"].ATexto();
                garante.TipoDocumentoId = r["tipo_documento_id"].ATexto();
                garante.NacionalidadId = r["nacionalidad_id"].ATexto();
                garante.Nombres = r["nombres"].ATexto();
                garante.Apellidos = r["apellidos"].ATexto();
                garante.Direccion = r["direccion"].ATexto();
            }
        }
        if (idGarante != null)
        {
            var cmdGarTel = conn.CreateCommand();
            cmdGarTel.CommandText = "SELECT numero FROM clientes_telefonos WHERE cliente_id = @idGarante ORDER BY principal DESC LIMIT 1";
            cmdGarTel.Parameters.AddWithValue("@idGarante", idGarante.Value);
            var numeroGarante = cmdGarTel.ExecuteScalar();
            garante.Telefono = numeroGarante == null || numeroGarante == DBNull.Value ? "" : numeroGarante.ATexto();
        }

        return new ClienteVM
        {
            Id = id,
            TipoDocumentoId = tipoDocumentoId,
            NacionalidadId = nacionalidadId,
            NumeroDocumento = numeroDocumento,
            Nombres = nombres,
            Apellidos = apellidos,
            FechaNacimiento = fechaNacimiento,
            EstadoCivil = estadoCivil,
            Correo = correo,
            Direccion = direccion,
            ReferenciaDireccion = referenciaDireccion,
            LimiteCredito = limiteCredito,
            Clasificacion = clasificacion,
            Estado = string.IsNullOrEmpty(estado) ? "Activo" : estado,
            Telefonos = telefonos,
            Laboral = laboral,
            Garante = garante,
            Familiares = familiares,
            Referencias = referencias
        };
    }

    private (List<TelefonoVM> telefonos, List<FamiliarVM> familiares, List<ReferenciaVM> referencias) LeerListasDelFormulario(IFormCollection form)
    {
        var tTipo = form["telefono_tipo"];
        var tNumero = form["telefono_numero"];
        var indicePrincipal = form["telefono_principal"].ToString();
        var telefonos = new List<TelefonoVM>();
        for (int i = 0; i < tNumero.Count; i++)
        {
            var numero = (tNumero[i] ?? "").Trim();
            if (numero == "") continue;
            telefonos.Add(new TelefonoVM
            {
                Tipo = i < tTipo.Count && !string.IsNullOrEmpty(tTipo[i]) ? tTipo[i]! : "Celular",
                Numero = numero,
                Principal = i.ToString() == indicePrincipal
            });
        }
        if (telefonos.Count > 0 && !telefonos.Any(t => t.Principal)) telefonos[0].Principal = true;

        var fTipo = form["familiar_tipo"];
        var fNombre = form["familiar_nombre"];
        var fParentesco = form["familiar_parentesco"];
        var fTelefono = form["familiar_telefono"];
        var fDireccion = form["familiar_direccion"];
        var familiares = new List<FamiliarVM>();
        for (int i = 0; i < fNombre.Count; i++)
        {
            var nombre = (fNombre[i] ?? "").Trim();
            if (nombre == "") continue;
            familiares.Add(new FamiliarVM
            {
                Tipo = i < fTipo.Count && !string.IsNullOrEmpty(fTipo[i]) ? fTipo[i]! : "Cercano",
                Nombre = nombre,
                Parentesco = i < fParentesco.Count ? (fParentesco[i] ?? "").Trim() : "",
                Telefono = i < fTelefono.Count ? (fTelefono[i] ?? "").Trim() : "",
                Direccion = i < fDireccion.Count ? (fDireccion[i] ?? "").Trim() : ""
            });
        }

        var rNombre = form["referencia_nombre"];
        var rTelefono = form["referencia_telefono"];
        var referencias = new List<ReferenciaVM>();
        for (int i = 0; i < rNombre.Count; i++)
        {
            var nombre = (rNombre[i] ?? "").Trim();
            if (nombre == "") continue;
            referencias.Add(new ReferenciaVM
            {
                Nombre = nombre,
                Telefono = i < rTelefono.Count ? (rTelefono[i] ?? "").Trim() : ""
            });
        }

        return (telefonos, familiares, referencias);
    }

    private ClienteVM ClienteDesdeFormulario(IFormCollection form, int? id, List<TelefonoVM> telefonos, List<FamiliarVM> familiares, List<ReferenciaVM> referencias)
    {
        return new ClienteVM
        {
            Id = id,
            TipoDocumentoId = form["tipo_documento_id"].ToString(),
            NacionalidadId = form["nacionalidad_id"].ToString(),
            NumeroDocumento = form["numero_documento"].ToString(),
            Nombres = form["nombres"].ToString(),
            Apellidos = form["apellidos"].ToString(),
            FechaNacimiento = form["fecha_nacimiento"].ToString(),
            EstadoCivil = form["estado_civil"].ToString(),
            Correo = form["correo"].ToString(),
            Direccion = form["direccion"].ToString(),
            ReferenciaDireccion = form["referencia_direccion"].ToString(),
            LimiteCredito = form["limite_credito"].ToString(),
            Clasificacion = form["clasificacion"].ToString(),
            Estado = string.IsNullOrEmpty(form["estado"].ToString()) ? "Activo" : form["estado"].ToString(),
            Telefonos = telefonos,
            Familiares = familiares,
            Referencias = referencias,
            Laboral = new LaboralVM
            {
                Empresa = form["laboral_empresa"].ToString(),
                CargoOcupacion = form["laboral_cargo"].ToString(),
                TiempoLaborando = form["laboral_tiempo"].ToString(),
                Sueldo = form["laboral_sueldo"].ToString(),
                TelefonoEmpresa = form["laboral_telefono"].ToString(),
                DireccionEmpresa = form["laboral_direccion"].ToString()
            },
            Garante = new GaranteVM
            {
                NumeroDocumento = form["garante_numero_documento"].ToString(),
                TipoDocumentoId = form["garante_tipo_documento_id"].ToString(),
                NacionalidadId = form["garante_nacionalidad_id"].ToString(),
                Nombres = form["garante_nombres"].ToString(),
                Apellidos = form["garante_apellidos"].ToString(),
                Telefono = form["garante_telefono"].ToString(),
                Direccion = form["garante_direccion"].ToString()
            }
        };
    }

    public IActionResult Nuevo(string? mensaje)
    {
        using var conn = Db.NuevaConexion();
        var vm = new ClienteFormVM
        {
            Cliente = ClienteVacio(),
            Catalogos = CargarCatalogos(conn),
            Error = null,
            Mensaje = mensaje
        };
        return View("Form", vm);
    }

    public IActionResult Editar(int id)
    {
        using var conn = Db.NuevaConexion();
        var catalogos = CargarCatalogos(conn);
        var cliente = CargarClienteCompleto(conn, id);
        if (cliente == null)
        {
            return Redirect("/Clientes/Consulta?error=Cliente no encontrado");
        }
        return View("Form", new ClienteFormVM { Cliente = cliente, Catalogos = catalogos, Error = null, Mensaje = null });
    }

    public IActionResult Buscar(string? documento)
    {
        documento = (documento ?? "").Trim();
        if (documento == "") return RedirectToAction("Nuevo");

        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id FROM clientes WHERE numero_documento = @numeroDocumento";
        cmd.Parameters.AddWithValue("@numeroDocumento", documento);
        var idEncontrado = cmd.ExecuteScalar();

        if (idEncontrado == null || idEncontrado == DBNull.Value)
        {
            var catalogos = CargarCatalogos(conn);
            var cliente = ClienteVacio();
            cliente.NumeroDocumento = documento;
            return View("Form", new ClienteFormVM
            {
                Cliente = cliente,
                Catalogos = catalogos,
                Error = "No se encontró ningún cliente con ese número de documento.",
                Mensaje = null
            });
        }

        return RedirectToAction("Editar", new { id = idEncontrado.AEntero() });
    }

    [HttpGet("Clientes/ApiBuscarGarante/{documento}")]
    public IActionResult ApiBuscarGarante(string documento)
    {
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, numero_documento, tipo_documento_id, nacionalidad_id, nombres, apellidos, direccion FROM clientes WHERE numero_documento = @numeroDocumento";
        cmd.Parameters.AddWithValue("@numeroDocumento", documento);

        int id; string numeroDocumento, tipoDocumentoId, nacionalidadId, nombres, apellidos, direccion;
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) return Json(new { encontrado = false });
            id = r["id"].AEntero();
            numeroDocumento = r["numero_documento"].ATexto();
            tipoDocumentoId = r["tipo_documento_id"].ATexto();
            nacionalidadId = r["nacionalidad_id"].ATexto();
            nombres = r["nombres"].ATexto();
            apellidos = r["apellidos"].ATexto();
            direccion = r["direccion"].ATexto();
        }

        var cmdTel = conn.CreateCommand();
        cmdTel.CommandText = "SELECT numero FROM clientes_telefonos WHERE cliente_id = @clienteId ORDER BY principal DESC LIMIT 1";
        cmdTel.Parameters.AddWithValue("@clienteId", id);
        var telObj = cmdTel.ExecuteScalar();
        var telefono = telObj == null || telObj == DBNull.Value ? "" : telObj.ATexto();

        return Json(new
        {
            encontrado = true,
            cliente = new
            {
                id,
                numero_documento = numeroDocumento,
                tipo_documento_id = tipoDocumentoId,
                nacionalidad_id = nacionalidadId,
                nombres,
                apellidos,
                direccion,
                telefono
            }
        });
    }

    [HttpPost]
    public IActionResult Guardar()
    {
        var form = Request.Form;
        using var conn = Db.NuevaConexion();
        var catalogos = CargarCatalogos(conn);
        int? clienteId = int.TryParse(form["id"], out var idParseado) && idParseado > 0 ? idParseado : null;

        string tipoDocumentoId = form["tipo_documento_id"].ToString();
        string nacionalidadId = form["nacionalidad_id"].ToString();
        string numeroDocumento = form["numero_documento"].ToString().Trim();
        string nombres = form["nombres"].ToString().Trim();
        string apellidos = form["apellidos"].ToString().Trim();
        string direccion = form["direccion"].ToString().Trim();
        string limiteCredito = form["limite_credito"].ToString();
        string clasificacion = form["clasificacion"].ToString();
        string garanteNumeroDocumento = form["garante_numero_documento"].ToString().Trim();

        var (telefonos, familiares, referencias) = LeerListasDelFormulario(form);

        var faltantes = new List<string>();
        if (string.IsNullOrEmpty(tipoDocumentoId)) faltantes.Add("Tipo de documento");
        if (string.IsNullOrEmpty(nacionalidadId)) faltantes.Add("Nacionalidad");
        if (numeroDocumento == "") faltantes.Add("Número de documento");
        if (nombres == "") faltantes.Add("Nombres");
        if (apellidos == "") faltantes.Add("Apellidos");
        if (direccion == "") faltantes.Add("Dirección");
        if (string.IsNullOrEmpty(limiteCredito)) faltantes.Add("Límite de crédito");
        if (string.IsNullOrEmpty(clasificacion)) faltantes.Add("Clasificación");
        if (telefonos.Count == 0) faltantes.Add("Al menos un teléfono");

        if (faltantes.Count > 0)
        {
            var cliente = ClienteDesdeFormulario(form, clienteId, telefonos, familiares, referencias);
            return View("Form", new ClienteFormVM { Cliente = cliente, Catalogos = catalogos, Error = "Falta: " + string.Join(", ", faltantes), Mensaje = null });
        }

        if (garanteNumeroDocumento != "" && garanteNumeroDocumento == numeroDocumento)
        {
            var cliente = ClienteDesdeFormulario(form, clienteId, telefonos, familiares, referencias);
            return View("Form", new ClienteFormVM { Cliente = cliente, Catalogos = catalogos, Error = "El garante no puede ser el mismo cliente.", Mensaje = null });
        }

        using var tx = conn.BeginTransaction();
        try
        {
            int idCliente;
            string? fechaNacimiento = form["fecha_nacimiento"].ToString();
            if (string.IsNullOrEmpty(fechaNacimiento)) fechaNacimiento = null;
            string? estadoCivil = form["estado_civil"].ToString();
            if (string.IsNullOrEmpty(estadoCivil)) estadoCivil = null;
            string? correo = form["correo"].ToString();
            if (string.IsNullOrEmpty(correo)) correo = null;
            string? referenciaDireccion = form["referencia_direccion"].ToString();
            if (string.IsNullOrEmpty(referenciaDireccion)) referenciaDireccion = null;
            string estado = form["estado"].ToString();
            if (string.IsNullOrEmpty(estado)) estado = "Activo";

            if (clienteId != null)
            {
                idCliente = clienteId.Value;

                var cmdUpd = conn.CreateCommand();
                cmdUpd.Transaction = tx;
                cmdUpd.CommandText = @"UPDATE clientes SET tipo_documento_id=@tipoDocumentoId, nacionalidad_id=@nacionalidadId,
                    numero_documento=@numeroDocumento, nombres=@nombres, apellidos=@apellidos, fecha_nacimiento=@fechaNacimiento,
                    estado_civil=@estadoCivil, correo=@correo, direccion=@direccion, referencia_direccion=@referenciaDireccion,
                    limite_credito=@limiteCredito, clasificacion=@clasificacion, estado=@estado WHERE id=@clienteId";
                cmdUpd.Parameters.AddWithValue("@tipoDocumentoId", tipoDocumentoId);
                cmdUpd.Parameters.AddWithValue("@nacionalidadId", nacionalidadId);
                cmdUpd.Parameters.AddWithValue("@numeroDocumento", numeroDocumento);
                cmdUpd.Parameters.AddWithValue("@nombres", nombres);
                cmdUpd.Parameters.AddWithValue("@apellidos", apellidos);
                cmdUpd.Parameters.AddWithValue("@fechaNacimiento", (object?)fechaNacimiento ?? DBNull.Value);
                cmdUpd.Parameters.AddWithValue("@estadoCivil", (object?)estadoCivil ?? DBNull.Value);
                cmdUpd.Parameters.AddWithValue("@correo", (object?)correo ?? DBNull.Value);
                cmdUpd.Parameters.AddWithValue("@direccion", direccion);
                cmdUpd.Parameters.AddWithValue("@referenciaDireccion", (object?)referenciaDireccion ?? DBNull.Value);
                cmdUpd.Parameters.AddWithValue("@limiteCredito", decimal.Parse(limiteCredito, CultureInfo.InvariantCulture));
                cmdUpd.Parameters.AddWithValue("@clasificacion", clasificacion);
                cmdUpd.Parameters.AddWithValue("@estado", estado);
                cmdUpd.Parameters.AddWithValue("@clienteId", idCliente);
                cmdUpd.ExecuteNonQuery();

                foreach (var tabla in new[] { "clientes_telefonos", "clientes_laborales", "clientes_familiares", "clientes_referencias", "clientes_garantes" })
                {
                    var cmdDel = conn.CreateCommand();
                    cmdDel.Transaction = tx;
                    cmdDel.CommandText = $"DELETE FROM {tabla} WHERE cliente_id=@clienteId";
                    cmdDel.Parameters.AddWithValue("@clienteId", idCliente);
                    cmdDel.ExecuteNonQuery();
                }
            }
            else
            {
                var cmdIns = conn.CreateCommand();
                cmdIns.Transaction = tx;
                cmdIns.CommandText = @"INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos,
                    fecha_nacimiento, estado_civil, correo, direccion, referencia_direccion, limite_credito, clasificacion, estado, usuario_creacion)
                    VALUES (@tipoDocumentoId, @nacionalidadId, @numeroDocumento, @nombres, @apellidos, @fechaNacimiento, @estadoCivil, @correo,
                    @direccion, @referenciaDireccion, @limiteCredito, @clasificacion, @estado, @usuarioCreacion)";
                cmdIns.Parameters.AddWithValue("@tipoDocumentoId", tipoDocumentoId);
                cmdIns.Parameters.AddWithValue("@nacionalidadId", nacionalidadId);
                cmdIns.Parameters.AddWithValue("@numeroDocumento", numeroDocumento);
                cmdIns.Parameters.AddWithValue("@nombres", nombres);
                cmdIns.Parameters.AddWithValue("@apellidos", apellidos);
                cmdIns.Parameters.AddWithValue("@fechaNacimiento", (object?)fechaNacimiento ?? DBNull.Value);
                cmdIns.Parameters.AddWithValue("@estadoCivil", (object?)estadoCivil ?? DBNull.Value);
                cmdIns.Parameters.AddWithValue("@correo", (object?)correo ?? DBNull.Value);
                cmdIns.Parameters.AddWithValue("@direccion", direccion);
                cmdIns.Parameters.AddWithValue("@referenciaDireccion", (object?)referenciaDireccion ?? DBNull.Value);
                cmdIns.Parameters.AddWithValue("@limiteCredito", decimal.Parse(limiteCredito, CultureInfo.InvariantCulture));
                cmdIns.Parameters.AddWithValue("@clasificacion", clasificacion);
                cmdIns.Parameters.AddWithValue("@estado", estado);
                cmdIns.Parameters.AddWithValue("@usuarioCreacion", UsuarioNombre ?? "");
                cmdIns.ExecuteNonQuery();
                idCliente = (int)cmdIns.LastInsertedId;
            }

            foreach (var tel in telefonos)
            {
                var cmdTel = conn.CreateCommand();
                cmdTel.Transaction = tx;
                cmdTel.CommandText = "INSERT INTO clientes_telefonos (cliente_id, tipo, numero, principal) VALUES (@clienteId, @tipo, @numero, @principal)";
                cmdTel.Parameters.AddWithValue("@clienteId", idCliente);
                cmdTel.Parameters.AddWithValue("@tipo", tel.Tipo);
                cmdTel.Parameters.AddWithValue("@numero", tel.Numero);
                cmdTel.Parameters.AddWithValue("@principal", tel.Principal ? 1 : 0);
                cmdTel.ExecuteNonQuery();
            }

            var laboralEmpresa = form["laboral_empresa"].ToString();
            var laboralCargo = form["laboral_cargo"].ToString();
            var laboralTiempo = form["laboral_tiempo"].ToString();
            var laboralSueldo = form["laboral_sueldo"].ToString();
            var laboralTelefono = form["laboral_telefono"].ToString();
            var laboralDireccion = form["laboral_direccion"].ToString();
            if (laboralEmpresa != "" || laboralCargo != "" || laboralSueldo != "")
            {
                var cmdLab = conn.CreateCommand();
                cmdLab.Transaction = tx;
                cmdLab.CommandText = @"INSERT INTO clientes_laborales (cliente_id, empresa, cargo_ocupacion, tiempo_laborando, sueldo, telefono_empresa, direccion_empresa)
                    VALUES (@clienteId, @empresa, @cargo, @tiempo, @sueldo, @telefonoEmpresa, @direccionEmpresa)";
                cmdLab.Parameters.AddWithValue("@clienteId", idCliente);
                cmdLab.Parameters.AddWithValue("@empresa", laboralEmpresa == "" ? DBNull.Value : laboralEmpresa);
                cmdLab.Parameters.AddWithValue("@cargo", laboralCargo == "" ? DBNull.Value : laboralCargo);
                cmdLab.Parameters.AddWithValue("@tiempo", laboralTiempo == "" ? DBNull.Value : laboralTiempo);
                cmdLab.Parameters.AddWithValue("@sueldo", laboralSueldo == "" ? DBNull.Value : decimal.Parse(laboralSueldo, CultureInfo.InvariantCulture));
                cmdLab.Parameters.AddWithValue("@telefonoEmpresa", laboralTelefono == "" ? DBNull.Value : laboralTelefono);
                cmdLab.Parameters.AddWithValue("@direccionEmpresa", laboralDireccion == "" ? DBNull.Value : laboralDireccion);
                cmdLab.ExecuteNonQuery();
            }

            if (garanteNumeroDocumento != "")
            {
                var cmdBuscaGarante = conn.CreateCommand();
                cmdBuscaGarante.Transaction = tx;
                cmdBuscaGarante.CommandText = "SELECT id FROM clientes WHERE numero_documento = @docGarante";
                cmdBuscaGarante.Parameters.AddWithValue("@docGarante", garanteNumeroDocumento);
                var existenteObj = cmdBuscaGarante.ExecuteScalar();

                int idGarante;
                if (existenteObj != null && existenteObj != DBNull.Value)
                { 
                    idGarante = existenteObj.AEntero();

                }
                else
                {
                    var garanteTipoDocumentoId = form["garante_tipo_documento_id"].ToString();
                    if (garanteTipoDocumentoId == "") garanteTipoDocumentoId = tipoDocumentoId;
                    var garanteNacionalidadId = form["garante_nacionalidad_id"].ToString();
                    if (garanteNacionalidadId == "") garanteNacionalidadId = nacionalidadId;

                    var cmdInsGarante = conn.CreateCommand();
                    cmdInsGarante.Transaction = tx;
                    cmdInsGarante.CommandText = @"INSERT INTO clientes (tipo_documento_id, nacionalidad_id, numero_documento, nombres, apellidos,
                        direccion, limite_credito, clasificacion, estado, usuario_creacion)
                        VALUES (@tipoDocumentoId, @nacionalidadId, @numeroDocumento, @nombres, @apellidos, @direccion, 0, 'C', 'Activo', @usuarioCreacion)";
                    cmdInsGarante.Parameters.AddWithValue("@tipoDocumentoId", garanteTipoDocumentoId);
                    cmdInsGarante.Parameters.AddWithValue("@nacionalidadId", garanteNacionalidadId);
                    cmdInsGarante.Parameters.AddWithValue("@numeroDocumento", garanteNumeroDocumento);
                    cmdInsGarante.Parameters.AddWithValue("@nombres", form["garante_nombres"].ToString());
                    cmdInsGarante.Parameters.AddWithValue("@apellidos", form["garante_apellidos"].ToString());
                    cmdInsGarante.Parameters.AddWithValue("@direccion", form["garante_direccion"].ToString());
                    cmdInsGarante.Parameters.AddWithValue("@usuarioCreacion", UsuarioNombre ?? "");
                    cmdInsGarante.ExecuteNonQuery();
                    idGarante = (int)cmdInsGarante.LastInsertedId;

                    var garanteTelefono = form["garante_telefono"].ToString();
                    if (garanteTelefono != "")
                    {
                        var cmdTelGarante = conn.CreateCommand();
                        cmdTelGarante.Transaction = tx;
                        cmdTelGarante.CommandText = "INSERT INTO clientes_telefonos (cliente_id, tipo, numero, principal) VALUES (@idGarante, 'Celular', @numero, 1)";
                        cmdTelGarante.Parameters.AddWithValue("@idGarante", idGarante);
                        cmdTelGarante.Parameters.AddWithValue("@numero", garanteTelefono);
                        cmdTelGarante.ExecuteNonQuery();
                    }
                }

                var cmdLiga = conn.CreateCommand();
                cmdLiga.Transaction = tx;
                cmdLiga.CommandText = "INSERT INTO clientes_garantes (cliente_id, garante_id) VALUES (@clienteId, @idGarante)";
                cmdLiga.Parameters.AddWithValue("@clienteId", idCliente);
                cmdLiga.Parameters.AddWithValue("@idGarante", idGarante);
                cmdLiga.ExecuteNonQuery();
            }

            // Familiares (opcional)
            foreach (var fam in familiares)
            {
                var cmdFam = conn.CreateCommand();
                cmdFam.Transaction = tx;
                cmdFam.CommandText = "INSERT INTO clientes_familiares (cliente_id, tipo, nombre, parentesco, telefono, direccion) VALUES (@clienteId, @tipo, @nombre, @parentesco, @telefono, @direccion)";
                cmdFam.Parameters.AddWithValue("@clienteId", idCliente);
                cmdFam.Parameters.AddWithValue("@tipo", fam.Tipo);
                cmdFam.Parameters.AddWithValue("@nombre", fam.Nombre);
                cmdFam.Parameters.AddWithValue("@parentesco", fam.Parentesco == "" ? DBNull.Value : fam.Parentesco);
                cmdFam.Parameters.AddWithValue("@telefono", fam.Telefono == "" ? DBNull.Value : fam.Telefono);
                cmdFam.Parameters.AddWithValue("@direccion", fam.Direccion == "" ? DBNull.Value : fam.Direccion);
                cmdFam.ExecuteNonQuery();
            }

            // Referencias (opcional, hasta 3)
            foreach (var refr in referencias.Take(3))
            {
                var cmdRefr = conn.CreateCommand();
                cmdRefr.Transaction = tx;
                cmdRefr.CommandText = "INSERT INTO clientes_referencias (cliente_id, nombre, telefono) VALUES (@clienteId, @nombre, @telefono)";
                cmdRefr.Parameters.AddWithValue("@clienteId", idCliente);
                cmdRefr.Parameters.AddWithValue("@nombre", refr.Nombre);
                cmdRefr.Parameters.AddWithValue("@telefono", refr.Telefono);
                cmdRefr.ExecuteNonQuery();
            }

            tx.Commit();
            return Redirect($"/Clientes/Editar/{idCliente}?mensaje=Guardado correctamente");
        }
        catch (Exception ex)
        {
            tx.Rollback();
            var mensajeError = ex is MySqlException mex && mex.Number == 1062
                ? "Ya existe un cliente con ese número de documento."
                : "Error al guardar: " + ex.Message;
            var clienteError = (clienteId != null ? CargarClienteCompleto(conn, clienteId.Value) : null) ?? ClienteVacio();
            return View("Form", new ClienteFormVM { Cliente = clienteError, Catalogos = catalogos, Error = mensajeError, Mensaje = null });
        }
    }

    public IActionResult Consulta(string? q, string? error)
    {
        var filtro = (q ?? "").Trim();
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();

        if (filtro != "")
        {
            cmd.CommandText = @"SELECT id, numero_documento, nombres, apellidos, correo, limite_credito, clasificacion, estado
                                 FROM clientes
                                 WHERE numero_documento LIKE @filtro OR nombres LIKE @filtro OR apellidos LIKE @filtro
                                 ORDER BY apellidos, nombres";
            cmd.Parameters.AddWithValue("@filtro", "%" + filtro + "%");
        }
        else
        {
            cmd.CommandText = @"SELECT id, numero_documento, nombres, apellidos, correo, limite_credito, clasificacion, estado
                                 FROM clientes ORDER BY apellidos, nombres LIMIT 50";
        }

        var clientes = new List<ClienteListaItemVM>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                clientes.Add(new ClienteListaItemVM
                {
                    Id = r["id"].AEntero(),
                    NumeroDocumento = r["numero_documento"].ATexto(),
                    Nombres = r["nombres"].ATexto(),
                    Apellidos = r["apellidos"].ATexto(),
                    Correo = r["correo"].ATexto(),
                    LimiteCredito = r["limite_credito"].ATexto(),
                    Clasificacion = r["clasificacion"].ATexto(),
                    Estado = r["estado"].ATexto()
                });
            }
        }

        return View("Consulta", new ConsultaClientesVM { Clientes = clientes, Filtro = filtro, Error = error });
    }
}
