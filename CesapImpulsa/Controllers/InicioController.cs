using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

public class InicioController : Controller
{
    [Authorize]
    public IActionResult Index()
        => User.IsInRole("Administrador")
            ? RedirectToAction("Talleres", "Administracion")
            : RedirectToAction("Index", "Catalogo");

    [AllowAnonymous, IgnoreAntiforgeryToken]
    public IActionResult Error()
    {
        var origen = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path;
        if (origen?.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) == true)
            return Problem(statusCode: 500, title: "Ocurrió un error al procesar la solicitud.");

        Response.StatusCode = 500;
        return View();
    }
}
