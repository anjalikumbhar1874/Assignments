using SmartTask.Core.Models;
using SmartTask.Core.Exceptions;
using SmartTask.Core.Data;

namespace SmartTask.Core.Services;

public class UserTaskManager : ITaskManager
{
    private List<TaskItem> _tasks = new();

    public void AddTask(TaskItem task)
    {
        if (!task.Validate()) throw new ArgumentException("Invalid task data provided.");
        task.Id = _tasks.Count > 0 ? _tasks.Max(t => t.Id) + 1 : 1;
        _tasks.Add(task);
    }

    public IEnumerable<TaskItem> GetAllTasks() => _tasks;

    // LINQ Usage
    public IEnumerable<TaskItem> GetByCategory(string category) =>
        _tasks.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

    public void DeleteTask(int id)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == id);
        if (task == null) throw new TaskNotFoundException(id);
        _tasks.Remove(task);
    }

    public async Task SaveDataAsync() => await FileHandler.SaveTasksAsync(_tasks);
    public async Task LoadDataAsync() => _tasks = await FileHandler.LoadTasksAsync();
}