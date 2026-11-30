using System;

namespace TaskFlow.Application.Exceptions;

public sealed class UserNotFoundException : Exception{ 
  public UserNotFoundException():
  base("O utilizador não foi encontrado."){  
    
  }

}
