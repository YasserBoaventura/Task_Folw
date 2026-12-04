using System;

namespace TaskFlow.Application.Exceptions.Coments;

public sealed class CommentNotFoundException : Exception{
  public CommentNotFoundException()
        : base("O comentário solicitado não existe.")
    {
    }
}


