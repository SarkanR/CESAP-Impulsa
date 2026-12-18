namespace CesapImpulsa.Models;

public class CarritoViewModel
{
    public List<Taller> Talleres { get; set; } = new();
    public int Cantidad => Talleres.Count;
    public decimal Total => Talleres.Sum(taller => taller.Precio);
    public bool PuedeConfirmar => Cantidad > 0 && Talleres.All(taller => taller.PuedeReservar);
}

public class ConfirmacionOrden
{
    public int OrdenId { get; set; }
    public decimal Total { get; set; }
    public string Codigo => $"IMP-{OrdenId:D5}";
}

public class Reserva
{
    public int OrdenId { get; set; }
    public DateTime FechaUtc { get; set; }
    public decimal Total { get; set; }
    public string Estado { get; set; } = string.Empty;
    public List<DetalleReserva> Detalles { get; set; } = new();
    public string Codigo => $"IMP-{OrdenId:D5}";
    public DateTime FechaLima => DateTime.SpecifyKind(FechaUtc.AddHours(-5), DateTimeKind.Unspecified);
    public bool PuedeCancelar => Estado == "Confirmada" &&
        Detalles.All(detalle => !detalle.Asistencia && detalle.InicioUtc > DateTime.UtcNow);
}

public class DetalleReserva
{
    public int Id { get; set; }
    public int TallerId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public DateTime InicioUtc { get; set; }
    public int DuracionMin { get; set; }
    public decimal Precio { get; set; }
    public bool Asistencia { get; set; }
    public bool Activa { get; set; }
    public DateTime InicioLima => DateTime.SpecifyKind(InicioUtc.AddHours(-5), DateTimeKind.Unspecified);
}
