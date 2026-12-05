using Microsoft.AspNetCore.Mvc;
using PrestamosWeb.Infra;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers;

public class TiposPrestamoController : BaseController
{
    public IActionResult Index(string? mensaje)
    {
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, nombre, descripcion, estado FROM tipos_prestamo ORDER BY nombre";

        var tipos = new List<TipoPrestamoVM>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                tipos.Add(new TipoPrestamoVM
                {
                    Id = r["id"].AEntero(),
                    Nombre = r["nombre"].ATexto(),
                    Descripcion = r["descripcion"].ATexto(),
                    Estado = r["estado"].ATexto()
                });
            }
        }

        ViewBag.Mensaje = mensaje;
        return View(tipos);
    }
    public IActionResult Nuevo()
    {
        return View("Form", new TipoPrestamoVM { Id = null, Nombre = "", Descripcion = "", Estado = "Activo" });
    }

    public IActionResult Editar(int id)
    {
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, nombre, descripcion, estado FROM tipos_prestamo WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);

        using var r = cmd.ExecuteReader();
        if (!r.Read()) return RedirectToAction("Index");

        var tipo = new TipoPrestamoVM
        {
            Id = r["id"].AEntero(),
            Nombre = r["nombre"].ATexto(),
            Descripcion = r["descripcion"].ATexto(),
            Estado = r["estado"].ATexto()
        };
        return View("Form", tipo);
    }

    [HttpPost]
    public IActionResult Guardar(string? id, string nombre, string? descripcion, string? estado)
    {
        nombre = (nombre ?? "").Trim();
        descripcion = (descripcion ?? "").Trim();
        estado = string.IsNullOrEmpty(estado) ? "Activo" : estado;

        string? error = null;
        if (nombre == "") error = "Falta: Nombre";
        else if (!System.Text.RegularExpressions.Regex.IsMatch(nombre, @"^[A-Za-zÁÉÍÓÚáéíóúÑñ ]+$"))
            error = "Falta: Nombre solo debe tener letras";
        else if (nombre.Length > 50)
            error = "Falta: Nombre es demasiado largo (máximo 50 caracteres)";
        else if (descripcion.Length > 255)
            error = "Falta: Descripción es demasiado larga (máximo 255 caracteres)";
        else if (estado != "Activo" && estado != "Inactivo")
            error = "Falta: Estado no válido";

        if (error != null)
        {
            ViewBag.Error = error;
            return View("Form", new TipoPrestamoVM
            {
                Id = int.TryParse(id, out var idParseado) ? idParseado : null,
                Nombre = nombre,
                Descripcion = descripcion ?? "",
                Estado = estado ?? "Activo"
            });
        }

        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();

        if (!string.IsNullOrEmpty(id))
        {
            cmd.CommandText = "UPDATE tipos_prestamo SET nombre=@nombre, descripcion=@descripcion, estado=@estado WHERE id=@id";
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@descripcion", string.IsNullOrEmpty(descripcion) ? DBNull.Value : descripcion);
            cmd.Parameters.AddWithValue("@estado", estado ?? "Activo");
            cmd.Parameters.AddWithValue("@id", id);
        }
        else
        {
            cmd.CommandText = "INSERT INTO tipos_prestamo (nombre, descripcion, estado) VALUES (@nombre, @descripcion, @estado)";
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@descripcion", string.IsNullOrEmpty(descripcion) ? DBNull.Value : descripcion);
            cmd.Parameters.AddWithValue("@estado", string.IsNullOrEmpty(estado) ? "Activo" : estado);
        }
        cmd.ExecuteNonQuery();

        return Redirect("/TiposPrestamo?mensaje=Guardado correctamente");
    }

    [HttpPost]
    public IActionResult Estado(int id)
    {
        using var conn = Db.NuevaConexion();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT estado FROM tipos_prestamo WHERE id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        var estadoActual = cmd.ExecuteScalar();

        if (estadoActual != null && estadoActual != DBNull.Value)
        {
            var nuevoEstado = estadoActual.ATexto() == "Activo" ? "Inactivo" : "Activo";
            var cmdUpd = conn.CreateCommand();
            cmdUpd.CommandText = "UPDATE tipos_prestamo SET estado=@estado WHERE id=@id";
            cmdUpd.Parameters.AddWithValue("@estado", nuevoEstado);
            cmdUpd.Parameters.AddWithValue("@id", id);
            cmdUpd.ExecuteNonQuery();
        }

        return RedirectToAction("Index");
    }
}
