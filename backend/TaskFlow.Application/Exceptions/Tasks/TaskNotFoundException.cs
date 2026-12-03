using System;

namespace TaskFlow.Application.Exceptions.Tasks;

public class TaskNotFoundException : Exception{ 
  public TaskNotFoundException()
         : base("A tarefa solicitada não existe."){   
    
  }
   

}
