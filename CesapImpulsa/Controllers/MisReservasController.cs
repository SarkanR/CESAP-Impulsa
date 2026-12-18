using CesapImpulsa.Data;
using CesapImpulsa.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

[Authorize(Roles = "Alumno")]
public class MisReservasController : Controller
{
    private readonly IReservaRepositorio _reservas;

    public MisReservasController(IReservaRepositorio reservas) => _reservas = reservas;

    [HttpGet]
    public async Task<IActionResult> Index(int? orden, CancellationToken cancelacion)
    {
        var reservas = await _reservas.ListarReservas(User.UsuarioId(), cancelacion);
        ViewBag.OrdenConfirmada = reservas.FirstOrDefault(item => item.OrdenId == orden && item.Estado == "Confirmada");
        return View(reservas);
    }
}
