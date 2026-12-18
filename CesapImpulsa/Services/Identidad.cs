using System.Security.Claims;

namespace CesapImpulsa.Services;

public static class Identidad
{
    public static int UsuarioId(this ClaimsPrincipal usuario)
        => int.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("La sesión no tiene identificador."));
}
