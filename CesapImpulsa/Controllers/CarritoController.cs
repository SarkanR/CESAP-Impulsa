using CesapImpulsa.Data;
using CesapImpulsa.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[Authorize(Roles = "Alumno")]
public class CarritoController : Controller
{
    private readonly IReservaRepositorio _reservas;

    public CarritoController(IReservaRepositorio reservas) => _reservas = reservas;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancelacion)
        => View(await _reservas.ListarCarrito(User.UsuarioId(), cancelacion));
}
