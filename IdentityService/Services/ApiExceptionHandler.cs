using IdentityService.DTOs;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Services
{
    public class ApiExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<ApiExceptionHandler> _logger;

        public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            int statusCode;
            string message;
            if (exception is ApiException apiException)
            {
                statusCode = apiException.StatusCode;
                message = apiException.Message;
            }
            else if (exception is DbUpdateConcurrencyException)
            {
                statusCode = 409;
                message = "Дані було змінено. Повторіть операцію.";
            }
            else if (FindSqlException(exception)?.Number is 2601 or 2627)
            {
                statusCode = 409;
                message = "Запис із такими даними вже існує.";
            }
            else if (FindSqlException(exception)?.Number is 1205 or 1222)
            {
                statusCode = 409;
                message = "Операцію не завершено. Спробуйте ще раз.";
            }
            else if (exception is BadHttpRequestException badRequest)
            {
                statusCode = badRequest.StatusCode;
                message = statusCode == 413 ? "Перевищено допустимий розмір запиту." : "Некоректний запит.";
            }
            else
            {
                _logger.LogError(exception, "Помилка обробки запиту.");
                statusCode = 500;
                message = "Внутрішня помилка сервера.";
            }
            httpContext.Response.StatusCode = statusCode;
            if (statusCode == 401)
            {
                httpContext.Response.Headers["WWW-Authenticate"] = "Bearer";
            }
            await httpContext.Response.WriteAsJsonAsync(new MessageResponse(message), cancellationToken);
            return true;
        }

        private static SqlException? FindSqlException(Exception exception)
        {
            Exception? current = exception;
            while (current != null)
            {
                if (current is SqlException sqlException)
                    return sqlException;
                current = current.InnerException;
            }
            return null;
        }
    }
}