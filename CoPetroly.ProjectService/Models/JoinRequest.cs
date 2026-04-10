using System.ComponentModel.DataAnnotations;

namespace CoPetroly.ProjectService.Models;

public class JoinRequest
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public Guid RoleId { get; set; }

    public Guid ApplicantId { get; set; }

    [MaxLength(100)]
    public string ApplicantName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
