using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using CoPetroly.ProjectService.Data;
using CoPetroly.ProjectService.DTOs;
using CoPetroly.ProjectService.Models;

namespace CoPetroly.ProjectService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<ProjectsController> _logger;

    public ProjectsController(AppDbContext db, ILogger<ProjectsController> logger)
    { _db = db; _logger = logger; }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string GetUserName() => User.FindFirstValue(ClaimTypes.Name) ?? "Unknown";

    [HttpGet]
    public async Task<ActionResult<List<ProjectDto>>> GetAll(
        [FromQuery] string? status, [FromQuery] string? type)
    {
        var q = _db.Projects.Include(p => p.Roles).Include(p => p.Tasks).AsQueryable();
        if (!string.IsNullOrEmpty(status)) q = q.Where(p => p.Status == status);
        if (!string.IsNullOrEmpty(type)) q = q.Where(p => p.Type == type);

        var projects = await q.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return Ok(projects.Select(ToDto).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> GetById(Guid id)
    {
        var p = await _db.Projects.Include(p => p.Roles)
            .Include(p => p.Tasks).Include(p => p.JoinRequests)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (p == null) return NotFound(new { message = "Project not found" });
        return Ok(ToDto(p));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectDto dto)
    {
        var project = new Project
        {
            Title = dto.Title,
            Description = dto.Description ?? string.Empty,
            OwnerId = GetUserId(),
            OwnerName = GetUserName(),
            Type = dto.Type ?? "Personal",
            Roles = dto.Roles?.Select(r => new Role
            {
                Title = r.Title,
                Major = r.Major ?? string.Empty,
                Skills = r.Skills ?? new()
            }).ToList() ?? new()
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Project created: {ProjectId} by {UserId}", project.Id, project.OwnerId);

        return Created($"/api/projects/{project.Id}",
            ToDto(await _db.Projects.Include(p => p.Roles).Include(p => p.Tasks)
                .FirstAsync(p => p.Id == project.Id)));
    }

    [Authorize]
    [HttpPost("{id:guid}/join")]
    public async Task<ActionResult<JoinRequestDto>> SendJoinRequest(Guid id, SendJoinRequestDto dto)
    {
        var project = await _db.Projects.Include(p => p.Roles).FirstOrDefaultAsync(p => p.Id == id);
        if (project == null) return NotFound(new { message = "Project not found" });

        var role = project.Roles.FirstOrDefault(r => r.Id == dto.RoleId);
        if (role == null) return BadRequest(new { message = "Role not found" });
        if (role.FilledByUserId != null) return BadRequest(new { message = "Role already filled" });

        var userId = GetUserId();
        if (await _db.JoinRequests.AnyAsync(j => j.ProjectId == id && j.ApplicantId == userId && j.Status == "Pending"))
            return Conflict(new { message = "You already have a pending request" });

        var req = new JoinRequest
        {
            ProjectId = id, RoleId = dto.RoleId,
            ApplicantId = userId, ApplicantName = GetUserName(),
            Message = dto.Message ?? string.Empty
        };
        _db.JoinRequests.Add(req);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Join request {ReqId} for project {ProjectId}", req.Id, id);

        return Created($"/api/projects/{id}", new JoinRequestDto(
            req.Id, req.ProjectId, req.RoleId, req.ApplicantId,
            req.ApplicantName, req.Message, req.Status, req.CreatedAt));
    }

    [Authorize]
    [HttpGet("{id:guid}/requests")]
    public async Task<ActionResult<List<JoinRequestDto>>> GetJoinRequests(Guid id)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project == null) return NotFound();
        if (project.OwnerId != GetUserId()) return Forbid();

        var reqs = await _db.JoinRequests.Where(j => j.ProjectId == id)
            .OrderByDescending(j => j.CreatedAt).ToListAsync();
        return Ok(reqs.Select(r => new JoinRequestDto(
            r.Id, r.ProjectId, r.RoleId, r.ApplicantId,
            r.ApplicantName, r.Message, r.Status, r.CreatedAt)).ToList());
    }

    [Authorize]
    [HttpPost("{id:guid}/requests/{reqId:guid}/accept")]
    public async Task<IActionResult> AcceptRequest(Guid id, Guid reqId)
    {
        var project = await _db.Projects.Include(p => p.Roles).FirstOrDefaultAsync(p => p.Id == id);
        if (project == null) return NotFound();
        if (project.OwnerId != GetUserId()) return Forbid();

        var req = await _db.JoinRequests.FindAsync(reqId);
        if (req == null || req.ProjectId != id) return NotFound();
        if (req.Status != "Pending") return BadRequest(new { message = "Already processed" });

        var role = project.Roles.FirstOrDefault(r => r.Id == req.RoleId);
        if (role == null) return NotFound();

        role.FilledByUserId = req.ApplicantId;
        role.FilledByName = req.ApplicantName;
        req.Status = "Accepted";
        await _db.SaveChangesAsync();
        _logger.LogInformation("Request {ReqId} accepted", reqId);
        return Ok(new { message = "Request accepted" });
    }

    [Authorize]
    [HttpPost("{id:guid}/requests/{reqId:guid}/decline")]
    public async Task<IActionResult> DeclineRequest(Guid id, Guid reqId)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project == null) return NotFound();
        if (project.OwnerId != GetUserId()) return Forbid();

        var req = await _db.JoinRequests.FindAsync(reqId);
        if (req == null || req.ProjectId != id) return NotFound();
        if (req.Status != "Pending") return BadRequest(new { message = "Already processed" });

        req.Status = "Declined";
        await _db.SaveChangesAsync();
        return Ok(new { message = "Request declined" });
    }

    private static ProjectDto ToDto(Project p) => new(
        p.Id, p.Title, p.Description, p.OwnerId, p.OwnerName,
        p.Status, p.Type, p.Progress,
        p.Roles.OrderBy(r => r.Title).Select(r => new RoleDto(r.Id, r.Title, r.Major, r.Skills, r.FilledByUserId, r.FilledByName)).ToList(),
        p.Tasks.Count, p.CreatedAt
    );
}
