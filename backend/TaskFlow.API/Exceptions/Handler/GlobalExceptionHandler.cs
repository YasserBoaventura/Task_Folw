
using Microsoft.AspNetCore.Diagnostics;
using TaskFlow.API.Exceptions.Response;
using TaskFlow.Application.Exceptions;
using TaskFlow.Application.Exceptions.Coments;
using TaskFlow.Application.Exceptions.Tasks;

namespace TaskFlow.API.Exceptions.Handler;

public sealed class GlobalExceptionHandler : IExceptionHandler{ 
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger){ 
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken){  
        var (statusCode, message) = exception switch
        {


        CommentNotFoundException =>
            (404, "O comentário solicitado não existe."),

        CommentForbiddenException =>
            (403, "Não tens permissão para realizar esta operação."),

        InvalidCommentException =>
            (400, "O conteúdo do comentário não pode estar vazio."),
                        
        TaskNotFoundException =>
        (404, "A tarefa solicitada não existe."),

        TaskForbiddenException =>
        (403, "Não tens permissão para realizar esta operação."),

        TaskAssignmentException =>
        (400, "O utilizador indicado não pertence a este projeto."),
                ProjectNotFoundException =>
                (404, "Projeto não encontrado."),

            ProjectForbiddenException =>
                (403, "Não tens permissão para realizar esta operação."),

            ArgumentException => 
                (400, exception.Message),

  ProjectMemberAlreadyExistsException => 
                (StatusCodes.Status409Conflict, "Este utilizador já é membro do projeto."),

    UserNotFoundException =>
    (StatusCodes.Status404NotFound, "O utilizador não foi encontrado."), 
    
            InvalidOperationException =>
                (400, exception.Message),

            _ =>
                (500, "Ocorreu um erro interno no servidor.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Erro interno.");
        }
        else
        {
            _logger.LogWarning(exception, "Pedido rejeitado.");
        }

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            new ErrorResponse
            {
                StatusCode = statusCode,
                Message = message,
                Detail = statusCode == 500 ? null : exception.Message,
                Timestamp = DateTimeOffset.UtcNow
            },
            cancellationToken);

        return true;
    }
}
