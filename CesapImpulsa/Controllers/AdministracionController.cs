using CesapImpulsa.Data;
using CesapImpulsa.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[Authorize(Roles = "Administrador")]
public class AdministracionController : Controller
{
    private readonly ITallerRepositorio _talleres;

    public AdministracionController(ITallerRepositorio talleres) => _talleres = talleres;

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Talleres));

    [HttpGet]
    public async Task<IActionResult> Areas(CancellationToken cancelacion)
        => View(await _talleres.ListarAreas(true, cancelacion));

    [HttpGet]
    public async Task<IActionResult> Talleres(CancellationToken cancelacion)
        => View(new CatalogoViewModel
        {
            Areas = await _talleres.ListarAreas(true, cancelacion),
            Talleres = await _talleres.ListarTalleres(null, null, true, cancelacion)
        });
}
