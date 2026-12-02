using System;

namespace TaskFlow.Application.DTOs.Tasks;

public class AssignTaskRequest{
  public Guid? AssignedToId { get; set; }

}
