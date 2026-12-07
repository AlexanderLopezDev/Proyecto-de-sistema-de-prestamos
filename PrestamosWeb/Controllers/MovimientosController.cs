using System;
using Microsoft.AspNetCore.Mvc;
using PrestamosWeb.Infra;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers
{
    public class MovimientosController : Controller
    {
        private MovimientosService CrearServicio()
        {
            return new MovimientosService(Db.ConnectionString);
        }

        // GET: /Movimientos?prestamoId=1
        [HttpGet]
        public IActionResult Index(int? prestamoId = null)
        {
            var servicio = CrearServicio();
            var movimientos = servicio.ListarMovimientos(prestamoId);
            ViewBag.PrestamoId = prestamoId;
            return View(movimientos);
        }

        // GET: /Movimientos/Registrar?prestamoId=1
        [HttpGet]
        public IActionResult Registrar(int? prestamoId = null)
        {
            var modelo = new RegistrarMovimientoRequest
            {
                PrestamoId = prestamoId ?? 0
            };
            return View(modelo);
        }

        // POST: /Movimientos/Registrar
        [HttpPost]
        public IActionResult Registrar(RegistrarMovimientoRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            try
            {
                var servicio = CrearServicio();
                int nuevoId = servicio.RegistrarMovimiento(request);
                TempData["MensajeExito"] = $"Movimiento #{nuevoId} registrado correctamente.";
                return RedirectToAction(nameof(Index), new { prestamoId = request.PrestamoId });
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(request);
            }
        }
    }
}