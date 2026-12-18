using CesapImpulsa.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CesapImpulsa.Controllers;

[Authorize(Roles = "Administrador")]
public class ConexionController : Controller
{
    private readonly ConexionBD _bd;
    private readonly ILogger<ConexionController> _logger;

    public ConexionController(ConexionBD bd, ILogger<ConexionController> logger)
    {
        _bd = bd;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancelacion)
    {
        try
        {
            await using var cn = await _bd.AbrirAsync(cancelacion);
            await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Talleres", cn);
            ViewBag.Total = await cmd.ExecuteScalarAsync(cancelacion);
            ViewBag.BaseDatos = cn.Database;
            ViewBag.Exito = true;
        }
        catch (SqlException error)
        {
            _logger.LogError(error, "Falló la conexión a CesapDB.");
            ViewBag.Exito = false;
        }
        return View();
    }
}
