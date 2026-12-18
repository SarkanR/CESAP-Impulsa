using CesapImpulsa.Models;

namespace CesapImpulsa.Data;

public interface IReservaRepositorio
{
    Task<CarritoViewModel> ListarCarrito(int usuarioId, CancellationToken cancelacion);
    Task AgregarCarrito(int usuarioId, int tallerId, CancellationToken cancelacion);
    Task QuitarCarrito(int usuarioId, int tallerId, CancellationToken cancelacion);
    Task<ConfirmacionOrden> Confirmar(int usuarioId, CancellationToken cancelacion);
    Task<List<Reserva>> ListarReservas(int usuarioId, CancellationToken cancelacion);
    Task Cancelar(int usuarioId, int ordenId, CancellationToken cancelacion);
    Task MarcarAsistencia(int detalleId, CancellationToken cancelacion);
    Task<ReporteViewModel> Reporte(FiltroReporte filtro, CancellationToken cancelacion);
}
