using SmartTask.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Register the Service
var manager = new UserTaskManager();

// 2. LOAD DATA FROM FILE ON STARTUP
// This ensures the internal List<TaskItem> isn't empty when the API starts
await manager.LoadDataAsync();

builder.Services.AddSingleton<ITaskManager>(manager);
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();