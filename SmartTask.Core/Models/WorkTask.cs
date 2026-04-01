using Microsoft.VisualBasic;
using SmartTask.Core.Models;
using static System.Net.WebRequestMethods;

public class WorkTask : TaskItem
{
    public override bool Validate() => !string.IsNullOrWhiteSpace(Title) && DueDate > DateTime.Now;
}

public class PersonalTask : TaskItem
{
    public override bool Validate() => !string.IsNullOrWhiteSpace(Title);
}