namespace EventsApi.Middleware;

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
            logger.LogError(exception, "Необработанное исключение при обработке запроса");

            context.Response.Clear();

            await Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Внутренняя ошибка сервера",
                detail: "При обработке запроса произошла непредвиденная ошибка.")
                .ExecuteAsync(context);
        }
    }
}
