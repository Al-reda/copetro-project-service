using System.ComponentModel.DataAnnotations;

namespace CoPetroly.ProjectService.Models;

public class Project
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public Guid OwnerId { get; set; }

    [MaxLength(100)]
    public string OwnerName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Status { get; set; } = "Open";

    [MaxLength(50)]
    public string Type { get; set; } = "Personal";

    public int Progress { get; set; } = 0;

    public List<Role> Roles { get; set; } = new();
    public List<JoinRequest> JoinRequests { get; set; } = new();
    public List<ProjectTask> Tasks { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Role
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Major { get; set; } = string.Empty;

    public List<string> Skills { get; set; } = new();

    public Guid? FilledByUserId { get; set; }

    [MaxLength(100)]
    public string? FilledByName { get; set; }

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
}
