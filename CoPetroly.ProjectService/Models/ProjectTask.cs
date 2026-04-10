using System.ComponentModel.DataAnnotations;

namespace CoPetroly.ProjectService.Models;

public class ProjectTask
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Status { get; set; } = "Todo";

    [MaxLength(20)]
    public string Priority { get; set; } = "Medium";

    public Guid? AssignedToId { get; set; }

    [MaxLength(100)]
    public string? AssignedToName { get; set; }

    public DateTime? Deadline { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
