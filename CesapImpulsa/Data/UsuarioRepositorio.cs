using System.Data;
using CesapImpulsa.Models;

namespace CesapImpulsa.Data;

public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly ConexionBD _bd;

    public UsuarioRepositorio(ConexionBD bd) => _bd = bd;

    public async Task<Usuario?> ObtenerAsync(string correo, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var comando = ConexionBD.Procedimiento(cn, "dbo.usp_Usuario_Obtener");
        ConexionBD.Parametro(comando, "@Correo", SqlDbType.NVarChar, correo, 150);
        await using var lector = await comando.ExecuteReaderAsync(cancelacion);
        if (!await lector.ReadAsync(cancelacion))
            return null;

        return new Usuario
        {
            Id = lector.GetInt32(0),
            Nombre = lector.GetString(1),
            Correo = lector.GetString(2),
            ClaveHash = lector.GetString(3),
            Rol = lector.GetString(4)
        };
    }
}
