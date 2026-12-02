using System;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Application.DTOs.Tasks;

public sealed class UpdateTaskStatusRequest{

      public StatusTask Status { get; set; }

}
