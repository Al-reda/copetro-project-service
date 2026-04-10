using Microsoft.EntityFrameworkCore;
using CoPetroly.ProjectService.Models;

namespace CoPetroly.ProjectService.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(e =>
        {
            e.Property(r => r.Skills).HasColumnType("text[]");
        });
        modelBuilder.Entity<Schedule>(e =>
        {
            e.HasIndex(s => s.UserId).IsUnique();
            e.Property(s => s.BusySlots).HasColumnType("text[]");
        });
    }
}
