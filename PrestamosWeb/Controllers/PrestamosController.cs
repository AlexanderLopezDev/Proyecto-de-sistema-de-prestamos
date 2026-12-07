using System;
using Microsoft.AspNetCore.Mvc;
using PrestamosWeb.Infra;
using PrestamosWeb.Models;

namespace PrestamosWeb.Controllers
{
    public class PrestamosController : Controller
    {
        private PrestamosService CrearServicio()
        {
            return new PrestamosService(Db.ConnectionString);
        }

        // GET: /Prestamos
        [HttpGet]
        public IActionResult Index()
        {
            var servicio = CrearServicio();
            var prestamos = servicio.ListarPrestamos();
            return View(prestamos);
        }

        // GET: /Prestamos/Crear
        [HttpGet]
        public IActionResult Crear()
        {
            return View(new CrearPrestamoRequest());
        }

        // POST: /Prestamos/Crear
        [HttpPost]
        public IActionResult Crear(CrearPrestamoRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            try
            {
                var servicio = CrearServicio();
                int nuevoId = servicio.RegistrarPrestamo(request);
                TempData["MensajeExito"] = $"Préstamo #{nuevoId} registrado correctamente.";
                return RedirectToAction(nameof(Detalle), new { id = nuevoId });
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(request);
            }
        }

        // GET: /Prestamos/Detalle/5
        [HttpGet]
        public IActionResult Detalle(int id)
        {
            var servicio = CrearServicio();
            var cuotas = servicio.ObtenerCuotasPorPrestamo(id);
            ViewBag.PrestamoId = id;
            return View(cuotas);
        }
    }
}