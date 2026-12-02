using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (HttpContext.Session.GetInt32("UsuarioId") == null)
        {
            return RedirectToAction("Login", "Account");
        }

        ViewBag.UsuarioNombre = HttpContext.Session.GetString("UsuarioNombre");
        ViewBag.UsuarioRol = HttpContext.Session.GetString("UsuarioRol");
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
