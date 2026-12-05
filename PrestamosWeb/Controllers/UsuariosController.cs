using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MySqlConnector;
using PrestamosWeb.Infra;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers;

public class UsuariosController : BaseController
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        base.OnActionExecuting(context);
        if (context.Result == null && UsuarioRol != "admin")
        {
            context.Result = new RedirectResult("/");
        }
    }

    public IActionResult Index(string? mensaje)
    {
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, nombre, correo, rol FROM usuarios ORDER BY nombre";

        var usuarios = new List<UsuarioVM>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                usuarios.Add(new UsuarioVM
                {
                    Id = r["id"].AEntero(),
                    Nombre = r["nombre"].ATexto(),
                    Correo = r["correo"].ATexto(),
                    Rol = r["rol"].ATexto()
                });
            }
        }

        ViewBag.Mensaje = mensaje;
        return View(usuarios);
    }

    public IActionResult Nuevo()
    {
        return View("Form", new UsuarioVM { Id = null, Rol = "normal" });
    }

    public IActionResult Editar(int id)
    {
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, nombre, correo, rol FROM usuarios WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);

        using var r = cmd.ExecuteReader();
        if (!r.Read()) return RedirectToAction("Index");

        var usuario = new UsuarioVM
        {
            Id = r["id"].AEntero(),
            Nombre = r["nombre"].ATexto(),
            Correo = r["correo"].ATexto(),
            Rol = r["rol"].ATexto()
        };
        return View("Form", usuario);
    }

    [HttpPost]
    public IActionResult Guardar(string? id, string nombre, string correo, string? contrasena, string rol)
    {
        nombre = (nombre ?? "").Trim();
        correo = (correo ?? "").Trim();
        rol = string.IsNullOrEmpty(rol) ? "normal" : rol;
        bool esNuevo = string.IsNullOrEmpty(id);

        var faltantes = new List<string>();
        if (nombre == "") faltantes.Add("Nombre");
        if (correo == "") faltantes.Add("Correo");
        if (esNuevo && string.IsNullOrEmpty(contrasena)) faltantes.Add("Contraseña");

        if (faltantes.Count > 0)
        {
            ViewBag.Error = "Falta: " + string.Join(", ", faltantes);
            return View("Form", new UsuarioVM
            {
                Id = int.TryParse(id, out var idFaltante) ? idFaltante : null,
                Nombre = nombre,
                Correo = correo,
                Rol = rol
            });
        }

        using var conn = Db.NuevaConexion();
        try
        {
            if (esNuevo)
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = "INSERT INTO usuarios (nombre, correo, contrasena, rol) VALUES (@nombre, @correo, @contrasena, @rol)";
                cmd.Parameters.AddWithValue("@nombre", nombre);
                cmd.Parameters.AddWithValue("@correo", correo);
                cmd.Parameters.AddWithValue("@contrasena", contrasena);
                cmd.Parameters.AddWithValue("@rol", rol);
                cmd.ExecuteNonQuery();
            }
            else if (string.IsNullOrEmpty(contrasena))
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE usuarios SET nombre=@nombre, correo=@correo, rol=@rol WHERE id=@id";
                cmd.Parameters.AddWithValue("@nombre", nombre);
                cmd.Parameters.AddWithValue("@correo", correo);
                cmd.Parameters.AddWithValue("@rol", rol);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            else
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE usuarios SET nombre=@nombre, correo=@correo, rol=@rol, contrasena=@contrasena WHERE id=@id";
                cmd.Parameters.AddWithValue("@nombre", nombre);
                cmd.Parameters.AddWithValue("@correo", correo);
                cmd.Parameters.AddWithValue("@rol", rol);
                cmd.Parameters.AddWithValue("@contrasena", contrasena);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            return Redirect("/Usuarios?mensaje=Guardado correctamente");
        }
        catch (Exception ex)
        {
            var mensajeError = ex is MySqlException mex && mex.Number == 1062
                ? "Ya existe un usuario con ese correo."
                : "Error al guardar: " + ex.Message;
            ViewBag.Error = mensajeError;
            return View("Form", new UsuarioVM
            {
                Id = int.TryParse(id, out var idError) ? idError : null,
                Nombre = nombre,
                Correo = correo,
                Rol = rol
            });
        }
    }
}