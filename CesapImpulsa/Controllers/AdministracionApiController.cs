using CesapImpulsa.Data;
using CesapImpulsa.Models;
using CesapImpulsa.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[ApiController, Authorize(Roles = "Administrador")]
[Route("api/administracion")]
public class AdministracionApiController : ControllerBase
{
    private readonly ITallerRepositorio _talleres;
    private readonly IReservaRepositorio _reservas;
    private readonly AvisosCupos _avisos;

    public AdministracionApiController(ITallerRepositorio talleres, IReservaRepositorio reservas, AvisosCupos avisos)
    {
        _talleres = talleres;
        _reservas = reservas;
        _avisos = avisos;
    }

    [HttpGet("areas")]
    public async Task<IActionResult> Areas(CancellationToken cancelacion)
        => Ok(await _talleres.ListarAreas(true, cancelacion));

    [HttpPost("areas")]
    public async Task<IActionResult> RegistrarArea(AreaEdicion modelo, CancellationToken cancelacion)
        => Created("/api/administracion/areas",
            new { id = await _talleres.GuardarArea(0, modelo.Nombre, cancelacion) });

    [HttpPut("areas/{id:int:min(1)}")]
    public async Task<IActionResult> ActualizarArea(int id, AreaEdicion modelo, CancellationToken cancelacion)
    {
        await _talleres.GuardarArea(id, modelo.Nombre, cancelacion);
        await _avisos.Publicar();
        return Ok(new { mensaje = "Área actualizada." });
    }

    [HttpDelete("areas/{id:int:min(1)}")]
    public async Task<IActionResult> DesactivarArea(int id, CancellationToken cancelacion)
    {
        await _talleres.DesactivarArea(id, cancelacion);
        await _avisos.Publicar();
        return Ok(new { mensaje = "Área desactivada." });
    }

    [HttpGet("talleres")]
    public async Task<IActionResult> Talleres(CancellationToken cancelacion)
        => Ok(await _talleres.ListarTalleres(null, null, true, cancelacion));

    [HttpGet("talleres/{id:int:min(1)}")]
    public async Task<IActionResult> Taller(int id, CancellationToken cancelacion)
    {
        var taller = await _talleres.ObtenerTaller(id, true, cancelacion);
        return taller is null ? NotFound() : Ok(taller);
    }

    [HttpPost("talleres")]
    public Task<IActionResult> RegistrarTaller(TallerEdicion modelo, CancellationToken cancelacion)
        => GuardarTaller(0, modelo, cancelacion);

    [HttpPut("talleres/{id:int:min(1)}")]
    public Task<IActionResult> ActualizarTaller(int id, TallerEdicion modelo, CancellationToken cancelacion)
        => GuardarTaller(id, modelo, cancelacion);

    private async Task<IActionResult> GuardarTaller(int id, TallerEdicion modelo, CancellationToken cancelacion)
    {
        if (modelo.InicioLima?.Year is < 2000 or > 2100)
            ModelState.AddModelError(nameof(modelo.InicioLima), "El año debe estar entre 2000 y 2100.");
        if (decimal.Round(modelo.Precio, 2) != modelo.Precio)
            ModelState.AddModelError(nameof(modelo.Precio), "El precio admite dos decimales.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var codigo = await _talleres.GuardarTaller(id, modelo, cancelacion);
        await _avisos.Publicar();
        if (id == 0)
            return Created($"/api/administracion/talleres/{codigo}", new { id = codigo });

        return Ok(new { id = codigo, mensaje = "Taller actualizado." });
    }

    [HttpDelete("talleres/{id:int:min(1)}")]
    public async Task<IActionResult> DesactivarTaller(int id, CancellationToken cancelacion)
    {
        await _talleres.DesactivarTaller(id, cancelacion);
        await _avisos.Publicar();
        return Ok(new { mensaje = "Taller desactivado." });
    }

    [HttpPost("asistencia/{detalleId:int:min(1)}")]
    public async Task<IActionResult> MarcarAsistencia(int detalleId, CancellationToken cancelacion)
    {
        await _reservas.MarcarAsistencia(detalleId, cancelacion);
        return Ok(new { mensaje = "Asistencia registrada." });
    }
}
