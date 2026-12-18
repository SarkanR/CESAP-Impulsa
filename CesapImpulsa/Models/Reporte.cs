namespace CesapImpulsa.Models;

public class FiltroReporte
{
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public int? AreaId { get; set; }
    public string? Estado { get; set; }
    public int Pagina { get; set; } = 1;
}

public class FilaReporte
{
    public int OrdenId { get; set; }
    public DateTime FechaUtc { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string Alumno { get; set; } = string.Empty;
    public int DetalleId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public DateTime InicioUtc { get; set; }
    public decimal Precio { get; set; }
    public bool Asistencia { get; set; }
    public string Codigo => $"IMP-{OrdenId:D5}";
    public DateTime FechaLima => DateTime.SpecifyKind(FechaUtc.AddHours(-5), DateTimeKind.Unspecified);
}

public class ReporteViewModel
{
    public List<FilaReporte> Filas { get; set; } = new();
    public List<Area> Areas { get; set; } = new();
    public FiltroReporte Filtro { get; set; } = new();
    public int TotalRegistros { get; set; }
    public int Pagina { get; set; } = 1;
    public int TotalPaginas { get; set; } = 1;
    public decimal ImporteConfirmado { get; set; }
    public int CuposConfirmados { get; set; }
    public int Asistencias { get; set; }
}
