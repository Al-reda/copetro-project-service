using System.ComponentModel.DataAnnotations;

namespace CoPetroly.ProjectService.Models;

public class Schedule
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public List<string> BusySlots { get; set; } = new();

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
