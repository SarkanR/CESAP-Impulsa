using CesapImpulsa.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var direccion = args.Length > 1 ? args[1] : "http://localhost:5091";
var tallerId = args.Length > 0 ? int.Parse(args[0]) : 1;

using var canal = GrpcChannel.ForAddress(direccion);
var cliente = new CuposTaller.CuposTallerClient(canal);
var respuesta = await cliente.ConsultarCuposAsync(new ConsultaCupos { TallerId = tallerId });
Console.WriteLine($"gRPC aprobado: {respuesta.Titulo} | {respuesta.CupoDisponible}/{respuesta.CupoTotal} cupos");
if (respuesta.TallerId != tallerId || respuesta.CupoDisponible < 0 ||
    respuesta.CupoDisponible > respuesta.CupoTotal)
    throw new InvalidOperationException("La respuesta gRPC es incorrecta.");

try
{
    await cliente.ConsultarCuposAsync(new ConsultaCupos { TallerId = 0 });
    throw new InvalidOperationException("El servicio aceptó un identificador inválido.");
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    Console.WriteLine("gRPC aprobado: identificador inválido rechazado.");
}
