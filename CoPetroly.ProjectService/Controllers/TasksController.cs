using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CoPetroly.ProjectService.Data;
using CoPetroly.ProjectService.DTOs;
using CoPetroly.ProjectService.Models;

namespace CoPetroly.ProjectService.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/tasks")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _db;
    public TasksController(AppDbContext db) { _db = db; }

    [HttpGet]
    public async Task<ActionResult<List<TaskDto>>> GetAll(Guid projectId)
    {
        var tasks = await _db.Tasks.Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.CreatedAt).ToListAsync();
        return Ok(tasks.Select(ToDto).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(Guid projectId, CreateTaskDto dto)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId))
            return NotFound(new { message = "Project not found" });

        var task = new ProjectTask
        {
            ProjectId = projectId, Title = dto.Title,
            Description = dto.Description ?? "", Priority = dto.Priority ?? "Medium",
            AssignedToId = dto.AssignedToId, AssignedToName = dto.AssignedToName,
            Deadline = dto.Deadline
        };
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        return Created($"/api/projects/{projectId}/tasks/{task.Id}", ToDto(task));
    }

    [HttpPut("{taskId:guid}")]
    public async Task<ActionResult<TaskDto>> Update(Guid projectId, Guid taskId, UpdateTaskDto dto)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == projectId);
        if (task == null) return NotFound();

        if (dto.Title != null) task.Title = dto.Title;
        if (dto.Description != null) task.Description = dto.Description;
        if (dto.Status != null) task.Status = dto.Status;
        if (dto.Priority != null) task.Priority = dto.Priority;
        if (dto.AssignedToId.HasValue) task.AssignedToId = dto.AssignedToId;
        if (dto.AssignedToName != null) task.AssignedToName = dto.AssignedToName;

        await _db.SaveChangesAsync();
        return Ok(ToDto(task));
    }

    [HttpDelete("{taskId:guid}")]
    public async Task<IActionResult> Delete(Guid projectId, Guid taskId)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == projectId);
        if (task == null) return NotFound();
        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static TaskDto ToDto(ProjectTask t) => new(
        t.Id, t.ProjectId, t.Title, t.Description, t.Status,
        t.Priority, t.AssignedToId, t.AssignedToName, t.Deadline, t.CreatedAt);
}
