using System.Security.Claims;
using CesapImpulsa.Data;
using CesapImpulsa.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CesapImpulsa.Controllers;

public class CuentaController : Controller
{
    private readonly IUsuarioRepositorio _usuarios;
    private readonly IPasswordHasher<Usuario> _hasher;

    public CuentaController(IUsuarioRepositorio usuarios, IPasswordHasher<Usuario> hasher)
    {
        _usuarios = usuarios;
        _hasher = hasher;
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Inicio");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(LoginViewModel modelo, CancellationToken cancelacion)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var usuario = await _usuarios.ObtenerAsync(modelo.Correo.Trim().ToLowerInvariant(), cancelacion);
        if (usuario is null ||
            _hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, modelo.Clave) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
            return View(modelo);
        }

        var identidad = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Role, usuario.Rol)
        }, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));

        if (Url.IsLocalUrl(modelo.ReturnUrl))
            return LocalRedirect(modelo.ReturnUrl!);

        return RedirectToAction("Index", "Inicio");
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [Authorize, HttpGet]
    public IActionResult Denegado()
    {
        Response.StatusCode = 403;
        return View();
    }
}
