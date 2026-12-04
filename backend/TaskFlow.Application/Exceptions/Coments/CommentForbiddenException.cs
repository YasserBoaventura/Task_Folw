using System;

namespace TaskFlow.Application.Exceptions.Coments;

public sealed class CommentForbiddenException : Exception{

    public CommentForbiddenException()
        : base("Não tens permissão para realizar esta operação.")
    {
    }

}
