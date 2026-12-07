using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PrestamosWeb.Infra;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers
{
    public class RecibosController : Controller
    {
        private RecibosIngresoService CrearServicio()
        {
            return new RecibosIngresoService(Db.ConnectionString);
        }

        // GET: /Recibos?prestamoId=1
        [HttpGet]
        public IActionResult Index(int? prestamoId = null)
        {
            var servicio = CrearServicio();
            var recibos = servicio.ListarRecibos(prestamoId);
            ViewBag.PrestamoId = prestamoId;
            return View(recibos);
        }

        // GET: /Recibos/Registrar?prestamoId=1
        [HttpGet]
        public IActionResult Registrar(int? prestamoId = null)
        {
            return View(new RegistrarReciboRequest
            {
                PrestamoId = prestamoId ?? 0
            });
        }

        // POST: /Recibos/Registrar
        [HttpPost]
        public IActionResult Registrar(RegistrarReciboRequest request)
        {
            if (!ModelState.IsValid)
                return View(request);

            try
            {
                request.UsuarioCreacion = HttpContext.Session.GetString("Usuario") ?? "admin";
                var servicio = CrearServicio();
                int reciboId = servicio.RegistrarRecibo(request);
                TempData["MensajeExito"] = "Recibo de ingreso registrado correctamente.";
                return RedirectToAction(nameof(Comprobante), new { id = reciboId });
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(request);
            }
        }

        // GET: /Recibos/Comprobante/5 (Impresión POS80 / A4, Compartir y Correo)
        [HttpGet]
        public IActionResult Comprobante(int id)
        {
            var servicio = CrearServicio();
            var recibo = servicio.ObtenerReciboPorId(id);
            if (recibo == null)
                return NotFound();

            return View(recibo);
        }
    }
}