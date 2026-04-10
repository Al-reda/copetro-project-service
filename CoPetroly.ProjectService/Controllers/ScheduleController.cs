using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using CoPetroly.ProjectService.Data;
using CoPetroly.ProjectService.DTOs;
using CoPetroly.ProjectService.Models;

namespace CoPetroly.ProjectService.Controllers;

[ApiController]
[Route("api/schedules")]
[Authorize]
public class ScheduleController : ControllerBase
{
    private readonly AppDbContext _db;
    public ScheduleController(AppDbContext db) { _db = db; }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPut("me")]
    public async Task<ActionResult<ScheduleDto>> UpdateMySchedule(UpdateScheduleDto dto)
    {
        var userId = GetUserId();
        var schedule = await _db.Schedules.FirstOrDefaultAsync(s => s.UserId == userId);
        if (schedule == null)
        {
            schedule = new Schedule { UserId = userId, BusySlots = dto.BusySlots };
            _db.Schedules.Add(schedule);
        }
        else
        {
            schedule.BusySlots = dto.BusySlots;
            schedule.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return Ok(new ScheduleDto(schedule.UserId, schedule.BusySlots, schedule.UpdatedAt));
    }

    [HttpGet("me")]
    public async Task<ActionResult<ScheduleDto>> GetMySchedule()
    {
        var s = await _db.Schedules.FirstOrDefaultAsync(s => s.UserId == GetUserId());
        if (s == null) return Ok(new ScheduleDto(GetUserId(), new List<string>(), DateTime.UtcNow));
        return Ok(new ScheduleDto(s.UserId, s.BusySlots, s.UpdatedAt));
    }

    [HttpGet("overlap")]
    public async Task<ActionResult<OverlapDto>> GetOverlap([FromQuery] string userIds)
    {
        var ids = userIds.Split(',').Select(Guid.Parse).ToList();
        var schedules = await _db.Schedules.Where(s => ids.Contains(s.UserId)).ToListAsync();

        var allSlots = new[] { "Sun","Mon","Tue","Wed","Thu" }
            .SelectMany(d => Enumerable.Range(8, 12).Select(h => $"{d}-{h}:00"))
            .ToList();

        var busySets = schedules.Select(s => s.BusySlots.ToHashSet()).ToList();
        var freeSlots = allSlots.Where(slot => !busySets.Any(b => b.Contains(slot))).ToList();

        return Ok(new OverlapDto(
            freeSlots,
            schedules.Select(s => new ScheduleDto(s.UserId, s.BusySlots, s.UpdatedAt)).ToList()
        ));
    }
}
