using System;
using System.IO;
using System.Text.Json;
using SmartTask.Core.Models;

namespace SmartTask.Core.Data;

public static class FileHandler
{
    // Use the explicit tasks.json in the ConsoleApp project output provided by the user
    // If you later want to make this configurable, replace this constant with a config value.
    private static string FilePath = @"C:\Users\AK123742\Desktop\.NET\SmartTaskManager\SmartTask.ConsoleApp\tasks.json";

    // Expose the path for debugging
    public static string GetFilePath() => FilePath;
    public static async Task SaveTasksAsync(List<TaskItem> tasks)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(tasks, options);
        var dir = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await File.WriteAllTextAsync(FilePath, json);
    }

    public static async Task<List<TaskItem>> LoadTasksAsync()
    {
        if (!File.Exists(FilePath)) return new List<TaskItem>();

        string json = await File.ReadAllTextAsync(FilePath);
        if (string.IsNullOrWhiteSpace(json)) return new List<TaskItem>();

        try
        {
            // Note: For simplicity we attempt to deserialize to a list of WorkTask.
            // If the file contains a single object or malformed JSON this can throw.
            // We catch exceptions and return an empty list while logging the error to the console for debugging.
            var tasks = JsonSerializer.Deserialize<List<WorkTask>>(json);
            return tasks?.Cast<TaskItem>().ToList() ?? new List<TaskItem>();
        }
        catch (JsonException jex)
        {
            Console.WriteLine($"Failed to deserialize tasks.json at {FilePath}: {jex.Message}");
            return new List<TaskItem>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unexpected error reading tasks.json at {FilePath}: {ex.Message}");
            return new List<TaskItem>();
        }
    }
}