using System;

namespace TaskFlow.Application.Exceptions.Attachments;

public sealed class AttachmentNotFoundException: Exception{
   public AttachmentNotFoundException()
        : base("Anexo não encontrado.")
    {
    }
}
