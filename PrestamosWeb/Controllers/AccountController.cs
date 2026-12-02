using Microsoft.AspNetCore.Mvc;
using PrestamosWeb.Infra;

namespace PrestamosWeb.Controllers;
public class AccountController : Controller
{
    [HttpGet]
    public IActionResult Login()
    {
        if (HttpContext.Session.GetInt32("UsuarioId") != null) return RedirectToAction("Index", "Home");
        ViewBag.Error = null;
        return View();
    }

    [HttpPost]
    public IActionResult Login(string nombre, string contrasena)
    {
        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(contrasena))
        {
            ViewBag.Error = "Completa usuario y contraseña.";
            return View();
        }

        try
        {
            using var conn = Db.NuevaConexion();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, nombre, rol FROM usuarios WHERE nombre = @nombre AND contrasena = @contrasena";
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@contrasena", contrasena);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                ViewBag.Error = "Usuario o contraseña incorrectos.";
                return View();
            }

            HttpContext.Session.SetInt32("UsuarioId", reader["id"].AEntero());
            HttpContext.Session.SetString("UsuarioNombre", reader["nombre"].ATexto());
            HttpContext.Session.SetString("UsuarioRol", reader["rol"].ATexto());

            return RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Error al conectar con la base de datos: " + ex.Message;
            return View();
        }
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
