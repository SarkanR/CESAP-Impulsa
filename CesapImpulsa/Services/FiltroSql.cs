using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace CesapImpulsa.Services;

public class FiltroSql : IExceptionFilter
{
    public void OnException(ExceptionContext contexto)
    {
        if (!contexto.HttpContext.Request.Path.StartsWithSegments("/api") ||
            contexto.Exception is not SqlException error)
            return;

        var estado = error.Number switch
        {
            51004 => StatusCodes.Status404NotFound,
            51001 or 51002 or 2601 or 2627 or 1205 => StatusCodes.Status409Conflict,
            _ => 0
        };

        if (estado == 0)
            return;

        var mensaje = error.Number switch
        {
            2601 or 2627 => "El registro ya existe.",
            1205 => "Otro usuario está reservando cupos. Vuelve a intentar.",
            _ => error.Message
        };

        contexto.Result = new ObjectResult(new ProblemDetails
        {
            Status = estado,
            Title = "No se pudo completar la operación",
            Detail = mensaje
        }) { StatusCode = estado };
        contexto.ExceptionHandled = true;
    }
}
