using System.Text.Json;
using EventsApi.Middleware;
using EventsApi.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventsApi.Tests;

public class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData(typeof(EventValidationException), 400, "Проверочное сообщение")]
    [InlineData(typeof(ArgumentNullException), 500, "При обработке запроса произошла непредвиденная ошибка.")]
    [InlineData(typeof(KeyNotFoundException), 404, "Проверочное сообщение")]
    [InlineData(typeof(InvalidOperationException), 500, "При обработке запроса произошла непредвиденная ошибка.")]
    public async Task InvokeAsync_ReturnsProblemDetails(
        Type exceptionType, int expectedStatus, string expectedDetail)
    {
        // Arrange
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Проверочное сообщение")!;
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        using var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = body;
        var middleware = new ExceptionHandlingMiddleware(
            _ => Task.FromException(exception),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        body.Position = 0;
        using var problem = await JsonDocument.ParseAsync(body);
        Assert.Equal(expectedStatus, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(expectedDetail, problem.RootElement.GetProperty("detail").GetString());
    }
}
