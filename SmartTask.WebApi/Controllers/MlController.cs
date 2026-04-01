using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Text.Json;
using System.Text;

namespace SmartTask.WebApi.Controllers;

[ApiController]
[Route("api/ml")]
public class MlController : ControllerBase
{
    private string FindScriptPath()
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 8; i++)
        {
            var candidate = Path.Combine(dir, "ml", "infer.py");
            if (System.IO.File.Exists(candidate)) return candidate;
            var parent = Path.GetDirectoryName(dir);
            if (string.IsNullOrEmpty(parent)) break;
            dir = parent;
        }
        // fallback to relative path
        return Path.Combine(Directory.GetCurrentDirectory(), "ml", "infer.py");
    }

    private (int exitCode, string stdout, string stderr) RunPython(string scriptPath, string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = $"\"{scriptPath}\" {args}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        return (proc.ExitCode, stdout, stderr);
    }

    [HttpPost("predict-duration")]
    public IActionResult PredictDuration([FromBody] JsonElement payload)
    {
        var script = FindScriptPath();
        if (!System.IO.File.Exists(script)) return Problem($"infer script not found at {script}");

        // write payload to temp file
        var temp = Path.GetTempFileName();
        System.IO.File.WriteAllText(temp, JsonSerializer.Serialize(payload));

        try
        {
            var args = $"predict-duration --input \"{temp}\"";
            var (code, stdout, stderr) = RunPython(script, args);
            if (code != 0)
            {
                return Problem($"Python inference failed: {stderr}");
            }

            var doc = JsonDocument.Parse(stdout);
            return Ok(JsonSerializer.Deserialize<object>(stdout));
        }
        catch (Exception ex)
        {
            return Problem(ex.Message);
        }
        finally
        {
            try { System.IO.File.Delete(temp); } catch { }
        }
    }

    [HttpPost("risk-score")]
    public IActionResult RiskScore([FromBody] JsonElement payload)
    {
        var script = FindScriptPath();
        if (!System.IO.File.Exists(script)) return Problem($"infer script not found at {script}");

        var temp = Path.GetTempFileName();
        System.IO.File.WriteAllText(temp, JsonSerializer.Serialize(payload));

        try
        {
            var args = $"risk-score --input \"{temp}\"";
            var (code, stdout, stderr) = RunPython(script, args);
            if (code != 0)
            {
                return Problem($"Python inference failed: {stderr}");
            }

            return Ok(JsonSerializer.Deserialize<object>(stdout));
        }
        catch (Exception ex)
        {
            return Problem(ex.Message);
        }
        finally
        {
            try { System.IO.File.Delete(temp); } catch { }
        }
    }
}