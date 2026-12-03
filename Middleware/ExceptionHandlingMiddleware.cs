namespace EventsApi.Middleware;

using EventsApi.Exceptions;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var (statusCode, title, detail) = GetProblem(exception);

            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "Необработанное исключение при обработке запроса");
            }

            context.Response.Clear();

            await Results.Problem(
                statusCode: statusCode,
                title: title,
                detail: detail)
                .ExecuteAsync(context);
        }
    }

    private static (int StatusCode, string Title, string Detail) GetProblem(Exception exception)
    {
        return exception switch
        {
            EventValidationException => (StatusCodes.Status400BadRequest, "Некорректный запрос", exception.Message),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Ресурс не найден", exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера",
                "При обработке запроса произошла непредвиденная ошибка.")
        };
    }
}
