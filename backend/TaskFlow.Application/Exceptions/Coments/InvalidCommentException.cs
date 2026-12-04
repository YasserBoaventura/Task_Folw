using System;

namespace TaskFlow.Application.Exceptions.Coments;

public sealed class InvalidCommentException : Exception{

    public InvalidCommentException()
        : base("O conteúdo do comentário não pode estar vazio.")
    {
    }

}
  