using System.Data;
using CesapImpulsa.Models;
using Microsoft.Data.SqlClient;

namespace CesapImpulsa.Data;

public class TallerRepositorio : ITallerRepositorio
{
    private readonly ConexionBD _bd;

    public TallerRepositorio(ConexionBD bd) => _bd = bd;

    public async Task<List<Area>> ListarAreas(bool incluirInactivas, CancellationToken cancelacion)
    {
        var areas = new List<Area>();
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Area_Listar");
        ConexionBD.Parametro(cmd, "@IncluirInactivas", SqlDbType.Bit, incluirInactivas);
        await using var dr = await cmd.ExecuteReaderAsync(cancelacion);
        while (await dr.ReadAsync(cancelacion))
        {
            areas.Add(new Area { Id = dr.GetInt32(0), Nombre = dr.GetString(1), Activo = dr.GetBoolean(2) });
        }
        return areas;
    }

    public async Task<int> GuardarArea(int id, string nombre, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Area_Guardar");
        ConexionBD.Parametro(cmd, "@Id", SqlDbType.Int, id);
        ConexionBD.Parametro(cmd, "@Nombre", SqlDbType.NVarChar, nombre.Trim(), 60);
        return (int)(await cmd.ExecuteScalarAsync(cancelacion)
            ?? throw new InvalidOperationException("No se recibió el código del área."));
    }

    public async Task DesactivarArea(int id, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Area_Desactivar");
        ConexionBD.Parametro(cmd, "@Id", SqlDbType.Int, id);
        await cmd.ExecuteNonQueryAsync(cancelacion);
    }

    public Task<List<Taller>> ListarTalleres(int? areaId, string? buscar, bool historico,
        CancellationToken cancelacion) => ConsultarTalleres(null, areaId, buscar, historico, cancelacion);

    public async Task<Taller?> ObtenerTaller(int id, bool historico, CancellationToken cancelacion)
    {
        var talleres = await ConsultarTalleres(id, null, null, historico, cancelacion);
        return talleres.SingleOrDefault();
    }

    private async Task<List<Taller>> ConsultarTalleres(int? id, int? areaId, string? buscar,
        bool historico, CancellationToken cancelacion)
    {
        var talleres = new List<Taller>();
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Taller_Listar");
        ConexionBD.Parametro(cmd, "@Id", SqlDbType.Int, id);
        ConexionBD.Parametro(cmd, "@AreaId", SqlDbType.Int, areaId);
        ConexionBD.Parametro(cmd, "@Buscar", SqlDbType.NVarChar, buscar, 120);
        ConexionBD.Parametro(cmd, "@IncluirHistorico", SqlDbType.Bit, historico);
        await using var dr = await cmd.ExecuteReaderAsync(cancelacion);
        while (await dr.ReadAsync(cancelacion))
            talleres.Add(LeerTaller(dr));
        return talleres;
    }

    public async Task<int> GuardarTaller(int id, TallerEdicion modelo, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Taller_Guardar");
        ConexionBD.Parametro(cmd, "@Id", SqlDbType.Int, id);
        ConexionBD.Parametro(cmd, "@AreaId", SqlDbType.Int, modelo.AreaId);
        ConexionBD.Parametro(cmd, "@Titulo", SqlDbType.NVarChar, modelo.Titulo.Trim(), 120);
        ConexionBD.Parametro(cmd, "@Descripcion", SqlDbType.NVarChar, modelo.Descripcion.Trim(), 350);
        ConexionBD.Parametro(cmd, "@Especialista", SqlDbType.NVarChar, modelo.Especialista.Trim(), 100);
        ConexionBD.Parametro(cmd, "@InicioUtc", SqlDbType.DateTime2,
            DateTime.SpecifyKind(modelo.InicioLima!.Value, DateTimeKind.Unspecified).AddHours(5));
        ConexionBD.Parametro(cmd, "@DuracionMin", SqlDbType.Int, modelo.DuracionMin);
        var precio = cmd.Parameters.Add("@Precio", SqlDbType.Decimal);
        precio.Precision = 10;
        precio.Scale = 2;
        precio.Value = modelo.Precio;
        ConexionBD.Parametro(cmd, "@CupoTotal", SqlDbType.Int, modelo.CupoTotal);
        return (int)(await cmd.ExecuteScalarAsync(cancelacion)
            ?? throw new InvalidOperationException("No se recibió el código del taller."));
    }

    public async Task DesactivarTaller(int id, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Taller_Desactivar");
        ConexionBD.Parametro(cmd, "@Id", SqlDbType.Int, id);
        await cmd.ExecuteNonQueryAsync(cancelacion);
    }

    internal static Taller LeerTaller(SqlDataReader dr)
    {
        return new Taller
        {
            Id = dr.GetInt32(0),
            AreaId = dr.GetInt32(1),
            Area = dr.GetString(2),
            Titulo = dr.GetString(3),
            Descripcion = dr.GetString(4),
            Especialista = dr.GetString(5),
            InicioUtc = ConexionBD.FechaUtc(dr, 6),
            DuracionMin = dr.GetInt32(7),
            Precio = dr.GetDecimal(8),
            CupoTotal = dr.GetInt32(9),
            CupoDisponible = dr.GetInt32(10),
            Activo = dr.GetBoolean(11),
            AreaActiva = dr.GetBoolean(12)
        };
    }
}
