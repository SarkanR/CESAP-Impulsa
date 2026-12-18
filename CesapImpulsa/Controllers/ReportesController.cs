using CesapImpulsa.Data;
using CesapImpulsa.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[Authorize(Roles = "Administrador")]
public class ReportesController : Controller
{
    private readonly ITallerRepositorio _talleres;
    private readonly IReservaRepositorio _reservas;

    public ReportesController(ITallerRepositorio talleres, IReservaRepositorio reservas)
    {
        _talleres = talleres;
        _reservas = reservas;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] FiltroReporte filtro, CancellationToken cancelacion)
    {
        var error = ValidarFiltro(filtro);
        if (error is not null)
            ModelState.AddModelError(string.Empty, error);

        var modelo = ModelState.IsValid
            ? await _reservas.Reporte(filtro, cancelacion)
            : new ReporteViewModel { Filtro = filtro };
        modelo.Areas = await _talleres.ListarAreas(true, cancelacion);
        return View(modelo);
    }

    [HttpGet("/api/reportes")]
    public async Task<IActionResult> Datos([FromQuery] FiltroReporte filtro, CancellationToken cancelacion)
    {
        var error = ValidarFiltro(filtro);
        if (error is not null)
            ModelState.AddModelError(string.Empty, error);
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        return Ok(await _reservas.Reporte(filtro, cancelacion));
    }

    private static string? ValidarFiltro(FiltroReporte filtro)
    {
        if (filtro.Desde?.Year is < 2000 or > 2100 || filtro.Hasta?.Year is < 2000 or > 2100)
            return "El año debe estar entre 2000 y 2100.";
        if (filtro.Desde.HasValue && filtro.Hasta.HasValue && filtro.Desde > filtro.Hasta)
            return "La fecha inicial debe ser anterior o igual a la final.";
        if (!string.IsNullOrEmpty(filtro.Estado) && filtro.Estado is not ("Confirmada" or "Cancelada"))
            return "Selecciona un estado válido.";

        filtro.Estado = string.IsNullOrEmpty(filtro.Estado) ? null : filtro.Estado;
        filtro.Pagina = Math.Max(1, filtro.Pagina);
        return null;
    }
}
