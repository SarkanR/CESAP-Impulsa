using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CesapImpulsa.Hubs;

[Authorize]
public class CuposHub : Hub
{
}
