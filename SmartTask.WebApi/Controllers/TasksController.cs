using Microsoft.AspNetCore.Mvc;
using SmartTask.Core.Models;
using SmartTask.Core.Services;
using SmartTask.Core.Data;

namespace SmartTask.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskManager _manager;

    public TasksController(ITaskManager manager) => _manager = manager;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var tasks = await FileHandler.LoadTasksAsync();
        return Ok(tasks);
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] WorkTask task)
    {
        var tasks = await FileHandler.LoadTasksAsync();
        // assign id
        task.Id = tasks.Count > 0 ? tasks.Max(t => t.Id) + 1 : 1;
        task.CreatedDate = DateTime.UtcNow;
        tasks.Add(task);
        await FileHandler.SaveTasksAsync(tasks);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var tasks = await FileHandler.LoadTasksAsync();
        var task = tasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return NotFound();
        tasks.Remove(task);
        await FileHandler.SaveTasksAsync(tasks);
        return NoContent();
    }
}