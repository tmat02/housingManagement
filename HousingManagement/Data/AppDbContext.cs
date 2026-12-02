using HousingManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Estate> Estates => Set<Estate>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentPhoto> IncidentPhotos => Set<IncidentPhoto>();
    public DbSet<IncidentComment> IncidentComments => Set<IncidentComment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Estate>().HasIndex(e => e.Name).IsUnique();

        b.Entity<User>().HasOne(u => u.Estate).WithMany(e => e.Users)
            .HasForeignKey(u => u.EstateId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Incident>().HasOne(i => i.Estate).WithMany(e => e.Incidents)
            .HasForeignKey(i => i.EstateId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Incident>().HasOne(i => i.Reporter).WithMany()
            .HasForeignKey(i => i.ReporterId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Incident>().HasOne(i => i.Worker).WithMany(w => w.Incidents)
            .HasForeignKey(i => i.WorkerId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<IncidentPhoto>().HasOne(p => p.Incident).WithMany(i => i.Photos)
            .HasForeignKey(p => p.IncidentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<IncidentComment>().HasOne(c => c.Incident).WithMany(i => i.Comments)
            .HasForeignKey(c => c.IncidentId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<IncidentComment>().HasOne(c => c.Author).WithMany()
            .HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}
