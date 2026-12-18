using CesapImpulsa.Models;

namespace CesapImpulsa.Data;

public interface IUsuarioRepositorio
{
    Task<Usuario?> ObtenerAsync(string correo, CancellationToken cancelacion);
}
