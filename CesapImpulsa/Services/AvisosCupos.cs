using CesapImpulsa.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace CesapImpulsa.Services;

public class AvisosCupos
{
    private readonly IHubContext<CuposHub> _hub;
    private readonly ILogger<AvisosCupos> _logger;

    public AvisosCupos(IHubContext<CuposHub> hub, ILogger<AvisosCupos> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task Publicar()
    {
        try
        {
            await _hub.Clients.All.SendAsync("CuposActualizados");
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "No se pudo enviar la actualización de cupos.");
        }
    }
}
