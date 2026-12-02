using System;

namespace TaskFlow.Application.Exceptions.Tasks;

public class TaskForbiddenException : Exception
{
    public TaskForbiddenException()
        : base("Não tens permissão para realizar esta operação.")
    { 
    }
}
