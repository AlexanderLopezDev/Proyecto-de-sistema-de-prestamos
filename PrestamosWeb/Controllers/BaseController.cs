using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PrestamosWeb.Controllers;

public class BaseController : Controller
{
    protected int? UsuarioId => HttpContext.Session.GetInt32("UsuarioId");
    protected string? UsuarioNombre => HttpContext.Session.GetString("UsuarioNombre");
    protected string? UsuarioRol => HttpContext.Session.GetString("UsuarioRol");

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (UsuarioId == null)
        {
            context.Result = new RedirectResult("/Account/Login");
            return;
        }
        ViewBag.UsuarioNombre = UsuarioNombre;
        ViewBag.UsuarioRol = UsuarioRol;
        base.OnActionExecuting(context);
    }
}
