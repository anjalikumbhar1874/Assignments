using SmartTask.Core.Models;
using SmartTask.Core.Services;
using SmartTask.Core.Data;
using SmartTask.Core.Exceptions;
using System.Globalization;

ITaskManager manager = new UserTaskManager();

// Load existing tasks from the JSON file at startup
await manager.LoadDataAsync();

// Print the full path to the tasks.json file for debugging
Console.WriteLine($"Tasks file path: {FileHandler.GetFilePath()}");

while (true)
{
    Console.WriteLine("\n==============================");
    Console.WriteLine("    SMART TASK MANAGER UI");
    Console.WriteLine("==============================");
    Console.WriteLine("1. Add New Task");
    Console.WriteLine("2. List All Tasks");
    Console.WriteLine("3. Delete Task by ID");
    Console.WriteLine("4. Mark task as complete give its ID");
    Console.WriteLine("5. Exit & Save");

    var input = Console.ReadLine();

    try
    {
        switch (input)
        {
            case "1":
                Console.WriteLine("\n--- Adding New Task ---");

                //1. Task Type Selection
                Console.Write("Select Task Type (1. Personal, 2. Work): ");
                string typeChoice = Console.ReadLine() ?? "1";

                // 2. Title & Description
                Console.Write("Enter Title: ");
                string title = Console.ReadLine() ?? "";

                Console.Write("Enter Description: ");
                string description = Console.ReadLine() ?? "";

                // 3. Category
                Console.Write("Enter Category: ");
                string category = Console.ReadLine() ?? "General";

                // 4. Due Date
                Console.Write("Enter Due Date (yyyy-mm-dd): ");
                if (!DateTime.TryParse(Console.ReadLine(), out DateTime dueDate))
                {
                    dueDate = DateTime.Now.AddDays(1);
                }

                // 5. Estimated Duration (minutes)
                Console.Write("Enter Estimated Duration (minutes, e.g. 60): ");
                int estimatedDuration = 0;
                if (!int.TryParse(Console.ReadLine(), out estimatedDuration))
                {
                    estimatedDuration = 60; // default 60 minutes
                }

                // 6. Priority
                Console.Write("Enter Priority (0=Low, 1=Normal, 2=High): ");
                int priority = 1;
                if (!int.TryParse(Console.ReadLine(), out priority))
                {
                    priority = 1;
                }

                // 5. Creation (Initializes IsCompleted as false by default)
                TaskItem newTask = typeChoice == "2" ? new PersonalTask() : new WorkTask();
                newTask.Title = title;
                newTask.Description = description;
                newTask.Category = category;
                newTask.DueDate = dueDate;
                newTask.EstimatedDurationMinutes = estimatedDuration;
                newTask.Priority = priority;
                newTask.IsCompleted = false;

                manager.AddTask(newTask);
                await manager.SaveDataAsync();
                Console.WriteLine("Task added successfully!");
                break;

            case "2":
                // List All (Include ML-related fields)
                var tasks = manager.GetAllTasks();
                Console.WriteLine($"\n{"ID",-3} | {"Title",-20} | {"Category",-12} | {"Status",-10} | {"Priority",-8}");
                foreach (var t in tasks)
                {
                    string status = t.IsCompleted ? "[DONE]" : "[PENDING]";
                    string est = t.EstimatedDurationMinutes.ToString();
                    string act = t.ActualDurationMinutes.HasValue ? t.ActualDurationMinutes.Value.ToString() : "-";
                    string createdDow = t.CreatedDate.DayOfWeek.ToString();
                    string delay = t.DelayDays.HasValue ? t.DelayDays.Value.ToString() : "-";

                    Console.WriteLine($"{t.Id,-3} | {t.Title,-20} | {t.Category,-12} | {status,-10} | {t.Priority,-8}");
                }
                break;

            case "3": // Delete Task by ID
                Console.Write("\nEnter Task ID to delete: ");
                if (int.TryParse(Console.ReadLine(), out int deleteId))
                {
                    try
                    {
                        manager.DeleteTask(deleteId);
                        await manager.SaveDataAsync();
                        Console.WriteLine($"Task {deleteId} deleted successfully.");
                    }
                    catch (TaskNotFoundException)
                    {
                        Console.WriteLine($"Task with ID {deleteId} not found.");
                    }
                }
                else
                {
                    Console.WriteLine("Invalid Task ID.");
                }
                break;

            case "4": // NEW: Mark Task Complete
                Console.Write("\nEnter Task ID to mark as Complete: ");
                if (int.TryParse(Console.ReadLine(), out int completeId))
                {
                    // Logic: Find the task in the list
                    var taskToComplete = manager.GetAllTasks().FirstOrDefault(t => t.Id == completeId);

                    if (taskToComplete != null)
                    {
                        taskToComplete.MarkComplete(); // Calls the method from TaskItem.cs
                        await manager.SaveDataAsync(); // Save the updated status to JSON
                        Console.WriteLine($"Task {completeId} is now marked as Completed!");
                    }
                    else
                    {
                        Console.WriteLine("Task ID not found.");
                    }
                }
                break;

            case "5": // Exit & Save
                try
                {
                    await manager.SaveDataAsync();
                    Console.WriteLine("Data saved. Exiting application.");
                }
                catch (Exception saveEx)
                {
                    Console.WriteLine($"Error saving data before exit: {saveEx.Message}");
                }
                return;

            default:
                Console.WriteLine("Invalid selection. Please try again.");
                break;
        }
    }
    catch (Exception ex)
    {
        // Session 3: Custom Exception Handling
        Console.WriteLine($"\n[ERROR] {ex.Message}");
    }
}