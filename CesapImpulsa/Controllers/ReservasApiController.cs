using CesapImpulsa.Data;
using CesapImpulsa.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[ApiController, Authorize(Roles = "Alumno")]
[Route("api/reservas")]
public class ReservasApiController : ControllerBase
{
    private readonly IReservaRepositorio _reservas;
    private readonly AvisosCupos _avisos;

    public ReservasApiController(IReservaRepositorio reservas, AvisosCupos avisos)
    {
        _reservas = reservas;
        _avisos = avisos;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancelacion)
        => Ok(await _reservas.ListarReservas(User.UsuarioId(), cancelacion));

    [HttpPost("{ordenId:int:min(1)}/cancelar")]
    public async Task<IActionResult> Cancelar(int ordenId, CancellationToken cancelacion)
    {
        await _reservas.Cancelar(User.UsuarioId(), ordenId, cancelacion);
        await _avisos.Publicar();
        return Ok(new { mensaje = "Reserva cancelada. Los cupos están disponibles nuevamente." });
    }
}
