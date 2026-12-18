using System.ComponentModel.DataAnnotations;

namespace CesapImpulsa.Models;

public class Area
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class AreaEdicion
{
    [Required(ErrorMessage = "Ingresa el nombre del área.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}
