using CesapImpulsa.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[ApiController, Authorize]
[Route("api/talleres")]
public class TalleresApiController : ControllerBase
{
    private readonly ITallerRepositorio _talleres;

    public TalleresApiController(ITallerRepositorio talleres) => _talleres = talleres;

    [HttpGet]
    public async Task<IActionResult> Listar(int? areaId, string? buscar, CancellationToken cancelacion)
    {
        if (buscar?.Length > 120)
            return BadRequest(new { mensaje = "La búsqueda admite hasta 120 caracteres." });

        return Ok(await _talleres.ListarTalleres(areaId, buscar, false, cancelacion));
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> Obtener(int id, CancellationToken cancelacion)
    {
        var taller = await _talleres.ObtenerTaller(id, false, cancelacion);
        return taller is null ? NotFound() : Ok(taller);
    }

    [HttpGet("/api/areas")]
    public async Task<IActionResult> Areas(CancellationToken cancelacion)
        => Ok(await _talleres.ListarAreas(false, cancelacion));
}
