using System;

namespace TaskFlow.Application.Exceptions.Tasks;

public class TaskAssignmentException : Exception
{
    public TaskAssignmentException()
        : base("O utilizador indicado não pertence a este projeto.")
     {
    }

}
