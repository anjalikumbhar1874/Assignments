using System;

namespace SmartTask.Core.Models;

public abstract class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }

    // New fields for ML dataset and tracking
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? CompletionDate { get; set; }
    public int EstimatedDurationMinutes { get; set; }
    public int? ActualDurationMinutes { get; set; }
    public int Priority { get; set; } = 0;
    public int? DelayDays { get; set; }

    public bool IsCompleted { get; set; }

    // When marking complete, populate completion metadata used for the dataset
    public void MarkComplete()
    {
        if (IsCompleted) return;

        CompletionDate = DateTime.UtcNow;
        IsCompleted = true;

        if (CompletionDate.HasValue)
        {
            ActualDurationMinutes = (int)Math.Round((CompletionDate.Value - CreatedDate).TotalMinutes);
            // Delay = completionDate - dueDate in days (negative => completed early)
            DelayDays = (int)(CompletionDate.Value.Date - DueDate.Date).TotalDays;
        }
    }

    // Polymorphism: Different tasks validate differently
    public abstract bool Validate();
}
