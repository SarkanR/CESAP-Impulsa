using CesapImpulsa.Data;
using CesapImpulsa.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[Authorize(Roles = "Alumno")]
public class CatalogoController : Controller
{
    private readonly ITallerRepositorio _talleres;

    public CatalogoController(ITallerRepositorio talleres) => _talleres = talleres;

    [HttpGet]
    public async Task<IActionResult> Index(int? areaId, string? buscar, CancellationToken cancelacion)
    {
        if (buscar?.Length > 120)
            buscar = buscar[..120];

        return View(new CatalogoViewModel
        {
            Areas = await _talleres.ListarAreas(false, cancelacion),
            Talleres = await _talleres.ListarTalleres(areaId, buscar, false, cancelacion),
            AreaId = areaId,
            Buscar = buscar
        });
    }
}
