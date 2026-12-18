using CesapImpulsa.Models;

namespace CesapImpulsa.Data;

public interface ITallerRepositorio
{
    Task<List<Area>> ListarAreas(bool incluirInactivas, CancellationToken cancelacion);
    Task<int> GuardarArea(int id, string nombre, CancellationToken cancelacion);
    Task DesactivarArea(int id, CancellationToken cancelacion);
    Task<List<Taller>> ListarTalleres(int? areaId, string? buscar, bool historico, CancellationToken cancelacion);
    Task<Taller?> ObtenerTaller(int id, bool historico, CancellationToken cancelacion);
    Task<int> GuardarTaller(int id, TallerEdicion modelo, CancellationToken cancelacion);
    Task DesactivarTaller(int id, CancellationToken cancelacion);
}
