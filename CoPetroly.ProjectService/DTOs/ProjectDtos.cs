using System.ComponentModel.DataAnnotations;

namespace CoPetroly.ProjectService.DTOs;

public record CreateProjectDto(
    [Required, MaxLength(200)] string Title,
    [MaxLength(1000)] string? Description,
    [MaxLength(50)] string? Type,
    List<CreateRoleDto>? Roles
);

public record CreateRoleDto(
    [Required] string Title,
    string? Major,
    List<string>? Skills
);

public record ProjectDto(
    Guid Id, string Title, string Description,
    Guid OwnerId, string OwnerName, string Status,
    string Type, int Progress,
    List<RoleDto> Roles, int TaskCount,
    DateTime CreatedAt
);

public record RoleDto(
    Guid Id, string Title, string Major,
    List<string> Skills, Guid? FilledByUserId, string? FilledByName
);

public record SendJoinRequestDto(
    [Required] Guid RoleId,
    string? Message
);

public record JoinRequestDto(
    Guid Id, Guid ProjectId, Guid RoleId,
    Guid ApplicantId, string ApplicantName,
    string Message, string Status, DateTime CreatedAt
);

public record CreateTaskDto(
    [Required] string Title,
    string? Description,
    string? Priority,
    Guid? AssignedToId,
    string? AssignedToName,
    DateTime? Deadline
);

public record UpdateTaskDto(
    string? Title, string? Description,
    string? Status, string? Priority,
    Guid? AssignedToId, string? AssignedToName
);

public record TaskDto(
    Guid Id, Guid ProjectId, string Title,
    string Description, string Status, string Priority,
    Guid? AssignedToId, string? AssignedToName,
    DateTime? Deadline, DateTime CreatedAt
);

public record UpdateScheduleDto(
    List<string> BusySlots
);

public record ScheduleDto(
    Guid UserId, List<string> BusySlots, DateTime UpdatedAt
);

public record OverlapDto(
    List<string> FreeSlots,
    List<ScheduleDto> MemberSchedules
);
