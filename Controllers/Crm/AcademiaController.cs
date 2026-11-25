using System.Text.Json;
using M2K.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

/// <summary>
/// Controller da Academia M2K Nexus.
/// Gerencia persistência de progresso de aprendizado individual com isolamento estrito por Tenant e Usuário.
/// </summary>
[ApiController]
[Route("api/crm/academia")]
[Authorize]
public sealed class AcademiaController(
    ICurrentUser currentUser,
    ITenantContext tenantContext,
    IWebHostEnvironment environment) : ControllerBase
{
    private static readonly object _fileLock = new();

    private string GetStorageFilePath()
    {
        var tenantId = tenantContext.TenantId?.ToString() ?? "global";
        var userId = currentUser.UserId ?? "anonymous";
        var baseDir = Path.Combine(environment.ContentRootPath, "Storage", "academia");
        if (!Directory.Exists(baseDir))
        {
            Directory.CreateDirectory(baseDir);
        }

        // Sanitização de caracteres para nome seguro
        var safeTenant = Path.GetInvalidFileNameChars().Aggregate(tenantId, (curr, c) => curr.Replace(c, '_'));
        var safeUser = Path.GetInvalidFileNameChars().Aggregate(userId, (curr, c) => curr.Replace(c, '_'));
        return Path.Combine(baseDir, $"progress_{safeTenant}_{safeUser}.json");
    }

    [HttpGet("progress")]
    public IActionResult GetProgress()
    {
        var filePath = GetStorageFilePath();
        lock (_fileLock)
        {
            if (!System.IO.File.Exists(filePath))
            {
                return Ok(new AcademiaProgressModel
                {
                    CompletedLessonIds = [],
                    LastLessonId = null,
                    LastWatchedAtUtc = null
                });
            }

            try
            {
                var json = System.IO.File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<AcademiaProgressModel>(json) ?? new AcademiaProgressModel();
                return Ok(data);
            }
            catch
            {
                return Ok(new AcademiaProgressModel
                {
                    CompletedLessonIds = [],
                    LastLessonId = null,
                    LastWatchedAtUtc = null
                });
            }
        }
    }

    [HttpPost("progress")]
    public IActionResult SaveProgress([FromBody] SaveProgressRequest request)
    {
        if (request == null)
        {
            return BadRequest(new { error = "INVALID_PAYLOAD", message = "Requisição inválida." });
        }

        var filePath = GetStorageFilePath();
        lock (_fileLock)
        {
            AcademiaProgressModel current = new();
            if (System.IO.File.Exists(filePath))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(filePath);
                    current = JsonSerializer.Deserialize<AcademiaProgressModel>(json) ?? new AcademiaProgressModel();
                }
                catch { /* fallback to new */ }
            }

            var set = new HashSet<string>(current.CompletedLessonIds ?? [], StringComparer.OrdinalIgnoreCase);

            if (request.CompletedLessonIds != null)
            {
                foreach (var id in request.CompletedLessonIds)
                {
                    if (!string.IsNullOrWhiteSpace(id)) set.Add(id.Trim());
                }
            }

            if (!string.IsNullOrWhiteSpace(request.LessonId))
            {
                var cleanId = request.LessonId.Trim();
                if (request.IsCompleted == true)
                {
                    set.Add(cleanId);
                }
                else if (request.IsCompleted == false)
                {
                    set.Remove(cleanId);
                }
                current.LastLessonId = cleanId;
            }

            if (!string.IsNullOrWhiteSpace(request.LastLessonId))
            {
                current.LastLessonId = request.LastLessonId.Trim();
            }

            current.CompletedLessonIds = [.. set];
            current.LastWatchedAtUtc = DateTime.UtcNow;

            var options = new JsonSerializerOptions { WriteIndented = true };
            var outputJson = JsonSerializer.Serialize(current, options);
            System.IO.File.WriteAllText(filePath, outputJson);

            return Ok(new
            {
                success = true,
                progress = current
            });
        }
    }

    [HttpPost("toggle-lesson")]
    public IActionResult ToggleLesson([FromBody] ToggleLessonRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.LessonId))
        {
            return BadRequest(new { error = "LESSON_ID_REQUIRED", message = "ID da aula é obrigatório." });
        }

        var lessonId = request.LessonId.Trim();
        var filePath = GetStorageFilePath();
        lock (_fileLock)
        {
            AcademiaProgressModel current = new();
            if (System.IO.File.Exists(filePath))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(filePath);
                    current = JsonSerializer.Deserialize<AcademiaProgressModel>(json) ?? new AcademiaProgressModel();
                }
                catch { }
            }

            var set = new HashSet<string>(current.CompletedLessonIds ?? [], StringComparer.OrdinalIgnoreCase);
            bool isNowCompleted;
            if (set.Contains(lessonId))
            {
                set.Remove(lessonId);
                isNowCompleted = false;
            }
            else
            {
                set.Add(lessonId);
                isNowCompleted = true;
            }

            current.LastLessonId = lessonId;
            current.CompletedLessonIds = [.. set];
            current.LastWatchedAtUtc = DateTime.UtcNow;

            var options = new JsonSerializerOptions { WriteIndented = true };
            var outputJson = JsonSerializer.Serialize(current, options);
            System.IO.File.WriteAllText(filePath, outputJson);

            return Ok(new
            {
                success = true,
                lessonId,
                isCompleted = isNowCompleted,
                completedCount = current.CompletedLessonIds.Count,
                progress = current
            });
        }
    }

    public sealed class AcademiaProgressModel
    {
        public List<string> CompletedLessonIds { get; set; } = [];
        public string? LastLessonId { get; set; }
        public DateTime? LastWatchedAtUtc { get; set; }
    }

    public sealed class SaveProgressRequest
    {
        public string? LessonId { get; set; }
        public bool? IsCompleted { get; set; }
        public string? LastLessonId { get; set; }
        public List<string>? CompletedLessonIds { get; set; }
    }

    public sealed class ToggleLessonRequest
    {
        public string LessonId { get; set; } = string.Empty;
    }
}
