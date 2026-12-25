using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Common;

/// <summary>Očekivana greška u poslovnoj logici; klijentu se vraća kao ProblemDetails.</summary>
public class AppException(int status, string message, string? code = null) : Exception(message)
{
    public int Status { get; } = status;
    /// <summary>Oznaka po kojoj frontend razlikuje greške iste vrste.</summary>
    public string? Code { get; } = code;

    public static AppException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    public static AppException Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);
    public static AppException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
    public static AppException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}

public class AppExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int Status, string Detail)? error = exception switch
        {
            AppException e => (e.Status, e.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Podaci su u međuvremenu promenjeni. Osvežite prikaz i pokušajte ponovo."),
            _ => null
        };
        if (error is null) return false;

        context.Response.StatusCode = error.Value.Status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails =
            {
                Status = error.Value.Status, Detail = error.Value.Detail,
                Extensions = { ["code"] = (exception as AppException)?.Code }
            }
        });
    }
}
