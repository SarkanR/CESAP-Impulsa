using System.Data;
using CesapImpulsa.Models;

namespace CesapImpulsa.Data;

public class ReservaRepositorio : IReservaRepositorio
{
    private readonly ConexionBD _bd;

    public ReservaRepositorio(ConexionBD bd) => _bd = bd;

    public async Task<CarritoViewModel> ListarCarrito(int usuarioId, CancellationToken cancelacion)
    {
        var carrito = new CarritoViewModel();
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Carrito_Listar");
        ConexionBD.Parametro(cmd, "@UsuarioId", SqlDbType.Int, usuarioId);
        await using var dr = await cmd.ExecuteReaderAsync(cancelacion);
        while (await dr.ReadAsync(cancelacion))
            carrito.Talleres.Add(TallerRepositorio.LeerTaller(dr));
        return carrito;
    }

    public Task AgregarCarrito(int usuarioId, int tallerId, CancellationToken cancelacion)
        => ModificarCarrito("dbo.usp_Carrito_Agregar", usuarioId, tallerId, cancelacion);

    public Task QuitarCarrito(int usuarioId, int tallerId, CancellationToken cancelacion)
        => ModificarCarrito("dbo.usp_Carrito_Quitar", usuarioId, tallerId, cancelacion);

    private async Task ModificarCarrito(string procedimiento, int usuarioId, int tallerId,
        CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, procedimiento);
        ConexionBD.Parametro(cmd, "@UsuarioId", SqlDbType.Int, usuarioId);
        ConexionBD.Parametro(cmd, "@TallerId", SqlDbType.Int, tallerId);
        await cmd.ExecuteNonQueryAsync(cancelacion);
    }

    public async Task<ConfirmacionOrden> Confirmar(int usuarioId, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Orden_Confirmar");
        ConexionBD.Parametro(cmd, "@UsuarioId", SqlDbType.Int, usuarioId);
        await using var dr = await cmd.ExecuteReaderAsync(cancelacion);
        if (!await dr.ReadAsync(cancelacion))
            throw new InvalidOperationException("No se encontró la confirmación de la reserva.");

        return new ConfirmacionOrden { OrdenId = dr.GetInt32(0), Total = dr.GetDecimal(1) };
    }

    public async Task<List<Reserva>> ListarReservas(int usuarioId, CancellationToken cancelacion)
    {
        var ordenes = new Dictionary<int, Reserva>();
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Orden_ListarUsuario");
        ConexionBD.Parametro(cmd, "@UsuarioId", SqlDbType.Int, usuarioId);
        await using var dr = await cmd.ExecuteReaderAsync(cancelacion);
        while (await dr.ReadAsync(cancelacion))
        {
            var ordenId = dr.GetInt32(0);
            if (!ordenes.TryGetValue(ordenId, out var orden))
            {
                orden = new Reserva
                {
                    OrdenId = ordenId, FechaUtc = ConexionBD.FechaUtc(dr, 1),
                    Total = dr.GetDecimal(2), Estado = dr.GetString(3)
                };
                ordenes.Add(ordenId, orden);
            }

            orden.Detalles.Add(new DetalleReserva
            {
                Id = dr.GetInt32(4),
                TallerId = dr.GetInt32(5),
                Titulo = dr.GetString(6),
                Area = dr.GetString(7),
                InicioUtc = ConexionBD.FechaUtc(dr, 8),
                DuracionMin = dr.GetInt32(9),
                Precio = dr.GetDecimal(10),
                Asistencia = dr.GetBoolean(11),
                Activa = dr.GetBoolean(12)
            });
        }
        return ordenes.Values.OrderByDescending(orden => orden.OrdenId).ToList();
    }

    public async Task Cancelar(int usuarioId, int ordenId, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Orden_Cancelar");
        ConexionBD.Parametro(cmd, "@UsuarioId", SqlDbType.Int, usuarioId);
        ConexionBD.Parametro(cmd, "@OrdenId", SqlDbType.Int, ordenId);
        await cmd.ExecuteNonQueryAsync(cancelacion);
    }

    public async Task MarcarAsistencia(int detalleId, CancellationToken cancelacion)
    {
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Orden_MarcarAsistencia");
        ConexionBD.Parametro(cmd, "@DetalleId", SqlDbType.Int, detalleId);
        await cmd.ExecuteNonQueryAsync(cancelacion);
    }

    public async Task<ReporteViewModel> Reporte(FiltroReporte filtro, CancellationToken cancelacion)
    {
        var reporte = new ReporteViewModel { Filtro = filtro };
        await using var cn = await _bd.AbrirAsync(cancelacion);
        await using var cmd = ConexionBD.Procedimiento(cn, "dbo.usp_Reporte_Reservas");
        ConexionBD.Parametro(cmd, "@DesdeUtc", SqlDbType.DateTime2,
            filtro.Desde?.ToDateTime(TimeOnly.MinValue).AddHours(5));
        ConexionBD.Parametro(cmd, "@HastaExclusivoUtc", SqlDbType.DateTime2,
            filtro.Hasta?.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(5));
        ConexionBD.Parametro(cmd, "@AreaId", SqlDbType.Int, filtro.AreaId);
        ConexionBD.Parametro(cmd, "@Estado", SqlDbType.VarChar, filtro.Estado, 15);
        ConexionBD.Parametro(cmd, "@Pagina", SqlDbType.Int, filtro.Pagina);
        ConexionBD.Parametro(cmd, "@Tamano", SqlDbType.Int, 6);
        await using var dr = await cmd.ExecuteReaderAsync(cancelacion);
        if (await dr.ReadAsync(cancelacion))
        {
            reporte.TotalRegistros = dr.GetInt32(0);
            reporte.Pagina = dr.GetInt32(1);
            reporte.TotalPaginas = dr.GetInt32(2);
            reporte.ImporteConfirmado = dr.GetDecimal(3);
            reporte.CuposConfirmados = dr.GetInt32(4);
            reporte.Asistencias = dr.GetInt32(5);
        }

        if (await dr.NextResultAsync(cancelacion))
        {
            while (await dr.ReadAsync(cancelacion))
            {
                reporte.Filas.Add(new FilaReporte
                {
                    OrdenId = dr.GetInt32(0),
                    FechaUtc = ConexionBD.FechaUtc(dr, 1),
                    Estado = dr.GetString(2),
                    Alumno = dr.GetString(3),
                    DetalleId = dr.GetInt32(4),
                    Titulo = dr.GetString(5),
                    Area = dr.GetString(6),
                    InicioUtc = ConexionBD.FechaUtc(dr, 7),
                    Precio = dr.GetDecimal(8),
                    Asistencia = dr.GetBoolean(9)
                });
            }
        }
        return reporte;
    }
}
