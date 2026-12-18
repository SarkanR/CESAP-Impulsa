using System.ComponentModel.DataAnnotations;

namespace CesapImpulsa.Models;

public class Taller
{
    public int Id { get; set; }
    public int AreaId { get; set; }
    public string Area { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Especialista { get; set; } = string.Empty;
    public DateTime InicioUtc { get; set; }
    public int DuracionMin { get; set; }
    public decimal Precio { get; set; }
    public int CupoTotal { get; set; }
    public int CupoDisponible { get; set; }
    public bool Activo { get; set; }
    public bool AreaActiva { get; set; }

    public DateTime InicioLima => DateTime.SpecifyKind(InicioUtc.AddHours(-5), DateTimeKind.Unspecified);
    public bool PuedeReservar => Activo && AreaActiva && CupoDisponible > 0 && InicioUtc > DateTime.UtcNow;
}

public class TallerEdicion
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un área.")]
    public int AreaId { get; set; }

    [Required, StringLength(120, MinimumLength = 4)]
    public string Titulo { get; set; } = string.Empty;

    [Required, StringLength(350, MinimumLength = 8)]
    public string Descripcion { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string Especialista { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona fecha y hora.")]
    public DateTime? InicioLima { get; set; }

    [Range(30, 240)]
    public int DuracionMin { get; set; }

    [Range(typeof(decimal), "0", "10000")]
    public decimal Precio { get; set; }

    [Range(1, 100)]
    public int CupoTotal { get; set; }
}

public class CatalogoViewModel
{
    public List<Area> Areas { get; set; } = new();
    public List<Taller> Talleres { get; set; } = new();
    public int? AreaId { get; set; }
    public string? Buscar { get; set; }
}
