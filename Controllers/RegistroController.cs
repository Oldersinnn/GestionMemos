using Gestion2.Data;
using Gestion2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization; // Ya estaba

namespace GestionAvanzadas.Controllers
{
    [Authorize]
    public class RegistroController : Controller
    {
        
        private readonly ApplicationDbContext _context;

        public RegistroController(ApplicationDbContext context)
        {
            _context = context;
        }

        

        // =========================================================================
        // 1. BÚSQUEDA Y CONSULTA AVANZADA (Index refactorizado)
        // =========================================================================

        public IActionResult Index(
            string buscar,
            string estatusFiltro,
            int? anioFiltro)
        {
            var query = _context.Memos.AsQueryable();

            // 1. Filtrar por Estatus
            if (!string.IsNullOrEmpty(estatusFiltro) && estatusFiltro != "Todos")
            {
                // 'Todos' es manejado por el valor nulo/vacío
                query = query.Where(m => m.Estatus == estatusFiltro);
            }

            // 2. Filtrar por Año
            if (anioFiltro.HasValue && anioFiltro.Value > 0)
            {
                query = query.Where(m => m.Año == anioFiltro.Value);
            }

            // 3. Filtrar por Texto (Asunto o De/Para)
            if (!string.IsNullOrEmpty(buscar))
            {
                query = query.Where(m =>
                    m.Asunto.Contains(buscar) ||
                    m.De.Contains(buscar) ||
                    m.Para.Contains(buscar));
            }

            var lista = query
                .OrderByDescending(m => m.Año)
                .ThenByDescending(m => m.Folio)
                .ToList();

            // Pasar filtros a la vista para mantener el estado
            ViewBag.Buscar = buscar;
            ViewBag.EstatusFiltro = estatusFiltro;
            ViewBag.AnioFiltro = anioFiltro;

            // Obtener lista de años para el filtro (opcional, mejora la UX)
            ViewBag.AniosDisponibles = _context.Memos
                .Select(m => m.Año)
                .Distinct()
                .OrderByDescending(a => a)
                .ToList();

            return View(lista);
        }

        // =========================================================================
        // 2. EDICIÓN (CRUD Ampliado)
        // =========================================================================

        // GET: Registro/Edit/5
        public IActionResult Edit(int id)
        {
            var memo = _context.Memos.Find(id);

            if (memo == null)
                return NotFound();

            // Opcional: Impedir edición si ya está cancelado
            if (memo.Estatus == "Cancelado")
            {
                // Puedes redirigir a Preview o mostrar un mensaje de error
                TempData["Error"] = "No se puede editar un memorándum que ya está Cancelado.";
                return RedirectToAction("Preview", new { id = id });
            }

            return View(memo);
        }

        // POST: Registro/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, [Bind("Id, De, Para, Asunto, Contenido, Folio, Año, FechaRegistro, Estatus, UsuarioRegistro")] MemoModel memo)
        {
            if (id != memo.Id)
                return NotFound();

            // Validar que el memo no haya sido cancelado entre el GET y el POST
            var memoExistente = _context.Memos.AsNoTracking().FirstOrDefault(m => m.Id == id);
            if (memoExistente != null && memoExistente.Estatus == "Cancelado")
            {
                TempData["Error"] = "El memorándum ya fue cancelado y no puede ser modificado.";
                return RedirectToAction("Preview", new { id = id });
            }


            // Mantener los campos generados automáticamente (Folio, Año, Estatus, etc.)
            // Ya que no se pasan en el formulario y son cruciales
            memo.Folio = memoExistente.Folio;
            memo.Año = memoExistente.Año;
            memo.FechaRegistro = memoExistente.FechaRegistro;
            memo.Estatus = memoExistente.Estatus;
            memo.UsuarioRegistro = memoExistente.UsuarioRegistro;

            // Opcional: Agregar campos de auditoría de modificación si los agregas al modelo
            // memo.FechaModificacion = DateTime.Now;
            // memo.UsuarioModificacion = HttpContext.Session.GetString("NumEmpleado") ?? "Sistema";

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(memo);
                    _context.SaveChanges();
                    TempData["Success"] = "El memorándum fue actualizado correctamente.";
                    return RedirectToAction(nameof(Preview), new { id = memo.Id });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Memos.Any(e => e.Id == memo.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(memo);
        }


        // =========================================================================
        // ACCIONES EXISTENTES (sin cambios, solo reorganizadas)
        // =========================================================================

        [HttpPost]
        public IActionResult Reactivar(int id)
        {
            var memo = _context.Memos.Find(id);

            if (memo == null)
            {
                return NotFound();
            }

            // 1. Cambiar estatus de nuevo a Activo
            if (memo.Estatus == "Cancelado")
            {
                memo.Estatus = "Activo";
                _context.Update(memo);

                // Opcional: Registrar la reactivación en la tabla de Cancelaciones
                // Puedes agregar un campo extra a CancelacionModel si quieres diferenciar
                // entre una cancelación y una reactivación. Por ahora, solo lo activamos.

                _context.SaveChanges();

                TempData["Success"] = $"El memorándum {memo.Folio}/{memo.Año} ha sido reactivado y ahora está Activo.";
            }

            // 2. Redirigir a la vista de previsualización para mostrar el nuevo estado
            return RedirectToAction(nameof(Preview), new { id = memo.Id });
        }

        public IActionResult Preview(int id)
        {
            // ... (Tu código actual de Preview) ...
            var memo = _context.Memos
                 .Include(m => m.Cancelaciones) // Incluimos las cancelaciones
                 .FirstOrDefault(m => m.Id == id);

            if (memo == null)
                return NotFound();

            // Si está cancelado, tomar la última cancelación y pasarla a la vista
            if (memo.Estatus == "Cancelado" && memo.Cancelaciones != null && memo.Cancelaciones.Any())
            {
                var cancelacion = memo.Cancelaciones
                    .OrderByDescending(c => c.FechaCancelacion)
                    .First();

                ViewBag.MotivoCancelacion = cancelacion.MotivoCancelacion;
                ViewBag.UsuarioCancelo = cancelacion.UsuarioCancelo;
                ViewBag.FechaCancelacion = cancelacion.FechaCancelacion;
            }

            // Pasar mensajes de éxito/error después de acciones
            ViewBag.Success = TempData["Success"];
            ViewBag.Error = TempData["Error"];

            return View(memo);
        }

        public IActionResult Cancel(int id)
        {
            // ... (Tu código actual de Cancel GET) ...
            var memo = _context.Memos.Find(id);
            if (memo == null) return NotFound();
            return View(memo);
        }

        [HttpPost]
        public IActionResult Cancel(int id, string motivo)
        {
            // ... (Tu código actual de Cancel POST) ...
            var memo = _context.Memos.Find(id);
            if (memo == null) return NotFound();

            // Cambiar estatus del memo
            memo.Estatus = "Cancelado";

            // Registrar cancelación en tabla separada
            var cancelacion = new CancelacionModel
            {
                MemoId = memo.Id,
                UsuarioCancelo = HttpContext.Session.GetString("NumEmpleado") ?? "Sistema",
                MotivoCancelacion = motivo,
                FechaCancelacion = DateTime.Now
            };

            _context.Cancelaciones.Add(cancelacion);
            _context.SaveChanges();

            TempData["Success"] = $"El memorándum {memo.Folio}/{memo.Año} ha sido cancelado.";

            // Redirige a Consultas de Activos para salir del flujo de cancelación
            return RedirectToAction("Consultas", "Home");
        }

        public IActionResult Delete(int id)
        {
            var memo = _context.Memos.Find(id);

            if (memo == null)
                return NotFound();

            // === APLICAR RESTRICCIÓN: SOLO ELIMINAR SI ESTÁ CANCELADO ===
            if (memo.Estatus != "Cancelado")
            {
                // Si el memo no está cancelado, enviamos un mensaje de error y redirigimos a Preview.
                TempData["Error"] = "Error: Solo se pueden eliminar permanentemente los memorándums que ya están Cancelados.";
                return RedirectToAction("Preview", new { id = id });
            }
            // ==========================================================

            // Primero elimina las entradas relacionadas (Cancelaciones)
            // Esto es crucial para evitar errores de llave foránea.
            var cancelaciones = _context.Cancelaciones.Where(c => c.MemoId == id);
            _context.Cancelaciones.RemoveRange(cancelaciones);

            // Luego elimina el memorándum
            _context.Remove(memo);
            _context.SaveChanges();

            TempData["Success"] = "El memorándum y su historial fueron eliminados permanentemente.";
            return RedirectToAction("Index"); // Redirige a la consulta general
        }

        public IActionResult ExportToExcel()
        {
            // ... (Tu código actual de Exportar) ...
            var memos = _context.Memos
                .Include(m => m.Cancelaciones)
                .ToList();

            using (var workbook = new XLWorkbook())
            {
                // ... (Resto de la lógica de exportación) ...
                var ws = workbook.Worksheets.Add("Memos");

                // Cabecera
                ws.Cell(1, 1).Value = "Folio";
                ws.Cell(1, 2).Value = "Año";
                ws.Cell(1, 3).Value = "De";
                ws.Cell(1, 4).Value = "Para";
                ws.Cell(1, 5).Value = "Fecha registro";
                ws.Cell(1, 6).Value = "Asunto";
                ws.Cell(1, 7).Value = "Contenido";
                ws.Cell(1, 8).Value = "Estatus";
                ws.Cell(1, 9).Value = "Usuario registro";
                ws.Cell(1, 10).Value = "Usuario Canceló";
                ws.Cell(1, 11).Value = "Motivo cancelación";
                ws.Cell(1, 12).Value = "Fecha cancelación";

                int row = 2;

                foreach (var memo in memos)
                {
                    ws.Cell(row, 1).Value = memo.Folio;
                    ws.Cell(row, 2).Value = memo.Año;
                    ws.Cell(row, 3).Value = memo.De;
                    ws.Cell(row, 4).Value = memo.Para;
                    ws.Cell(row, 5).Value = memo.FechaRegistro.ToString("dd/MM/yyyy");
                    ws.Cell(row, 6).Value = memo.Asunto;
                    ws.Cell(row, 7).Value = memo.Contenido;
                    ws.Cell(row, 8).Value = memo.Estatus;
                    ws.Cell(row, 9).Value = memo.UsuarioRegistro; // Siempre usuario registro

                    // CANCELACIÓN SOLO SI EXISTE
                    if (memo.Estatus == "Cancelado" && memo.Cancelaciones != null && memo.Cancelaciones.Any())
                    {
                        var cancel = memo.Cancelaciones
                            .OrderByDescending(c => c.FechaCancelacion)
                            .First();

                        ws.Cell(row, 10).Value = cancel.UsuarioCancelo ?? "";
                        ws.Cell(row, 11).Value = cancel.MotivoCancelacion ?? "";
                        ws.Cell(row, 12).Value = cancel.FechaCancelacion.ToString("dd/MM/yyyy HH:mm") ?? "";
                    }
                    else
                    {
                        // Si no está cancelado, deja columnas vacías
                        ws.Cell(row, 10).Value = "";
                        ws.Cell(row, 11).Value = "";
                        ws.Cell(row, 12).Value = "";
                    }

                    row++;
                }

                ws.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var fileName = $"Memos_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }
    }
}