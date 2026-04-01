using SmartTask.Core.Models;

namespace SmartTask.Core.Services;

public interface ITaskManager
{
    void AddTask(TaskItem task);
    IEnumerable<TaskItem> GetAllTasks();
    IEnumerable<TaskItem> GetByCategory(string category);
    void DeleteTask(int id);
    Task SaveDataAsync();
    Task LoadDataAsync();
}