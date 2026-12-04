using System;
using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Application.DTOs.Coments;

public sealed class UpdateCommentRequest{
      
     [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
  

}
