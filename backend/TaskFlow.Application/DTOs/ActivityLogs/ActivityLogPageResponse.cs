using System;

namespace TaskFlow.Application.DTOs.ActivityLogs;

public sealed class ActivityLogPageResponse{


    public IReadOnlyList<ActivityLogResponse> Items { get; set; }
        = new List<ActivityLogResponse>();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages => PageSize == 0
        ? 0
        : (int)Math.Ceiling((double)TotalCount / PageSize);
}


