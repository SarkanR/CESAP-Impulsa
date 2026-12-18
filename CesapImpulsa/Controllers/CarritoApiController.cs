using CesapImpulsa.Data;
using CesapImpulsa.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[ApiController, Authorize(Roles = "Alumno")]
[Route("api/carrito")]
public class CarritoApiController : ControllerBase
{
    private readonly IReservaRepositorio _reservas;
    private readonly AvisosCupos _avisos;

    public CarritoApiController(IReservaRepositorio reservas, AvisosCupos avisos)
    {
        _reservas = reservas;
        _avisos = avisos;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancelacion)
        => Ok(await _reservas.ListarCarrito(User.UsuarioId(), cancelacion));

    [HttpPost("{tallerId:int:min(1)}")]
    public async Task<IActionResult> Agregar(int tallerId, CancellationToken cancelacion)
    {
        var usuarioId = User.UsuarioId();
        await _reservas.AgregarCarrito(usuarioId, tallerId, cancelacion);
        return Ok(await _reservas.ListarCarrito(usuarioId, cancelacion));
    }

    [HttpDelete("{tallerId:int:min(1)}")]
    public async Task<IActionResult> Quitar(int tallerId, CancellationToken cancelacion)
    {
        var usuarioId = User.UsuarioId();
        await _reservas.QuitarCarrito(usuarioId, tallerId, cancelacion);
        return Ok(await _reservas.ListarCarrito(usuarioId, cancelacion));
    }

    [HttpPost("confirmar")]
    public async Task<IActionResult> Confirmar(CancellationToken cancelacion)
    {
        var orden = await _reservas.Confirmar(User.UsuarioId(), cancelacion);
        await _avisos.Publicar();
        return Ok(orden);
    }
}
