using System.Data;
using Microsoft.Data.SqlClient;

namespace CesapImpulsa.Data;

public class ConexionBD
{
    private readonly string _cadena;

    public ConexionBD(IConfiguration configuracion)
    {
        _cadena = configuracion.GetConnectionString("CesapDB")
            ?? throw new InvalidOperationException("Falta la cadena de conexión CesapDB.");
    }

    public async Task<SqlConnection> AbrirAsync(CancellationToken cancelacion)
    {
        var conexion = new SqlConnection(_cadena);
        try
        {
            await conexion.OpenAsync(cancelacion);
            return conexion;
        }
        catch
        {
            await conexion.DisposeAsync();
            throw;
        }
    }

    internal static SqlCommand Procedimiento(SqlConnection conexion, string nombre)
        => new(nombre, conexion) { CommandType = CommandType.StoredProcedure };

    internal static void Parametro(SqlCommand comando, string nombre, SqlDbType tipo,
        object? valor, int tamano = 0)
    {
        var parametro = tamano > 0
            ? comando.Parameters.Add(nombre, tipo, tamano)
            : comando.Parameters.Add(nombre, tipo);
        parametro.Value = valor ?? DBNull.Value;
    }

    internal static DateTime FechaUtc(SqlDataReader lector, int columna)
        => DateTime.SpecifyKind(lector.GetDateTime(columna), DateTimeKind.Utc);
}
