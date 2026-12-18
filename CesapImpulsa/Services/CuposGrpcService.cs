using CesapImpulsa.Data;
using CesapImpulsa.Grpc;
using Grpc.Core;

namespace CesapImpulsa.Services;

public class CuposGrpcService : CuposTaller.CuposTallerBase
{
    private readonly ITallerRepositorio _talleres;

    public CuposGrpcService(ITallerRepositorio talleres) => _talleres = talleres;

    public override async Task<RespuestaCupos> ConsultarCupos(ConsultaCupos solicitud, ServerCallContext contexto)
    {
        if (solicitud.TallerId < 1)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Indique un código válido."));

        var taller = await _talleres.ObtenerTaller(solicitud.TallerId, false, contexto.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "Taller no disponible."));

        return new RespuestaCupos
        {
            TallerId = taller.Id,
            Titulo = taller.Titulo,
            CupoTotal = taller.CupoTotal,
            CupoDisponible = taller.CupoDisponible
        };
    }
}
