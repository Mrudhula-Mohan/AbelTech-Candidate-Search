using CandidateSearch.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CandidateSearch.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tenant> Tenants { get; set; }

    public DbSet<User> Users { get; set; }

    public DbSet<Candidate> Candidates { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Tenant - User: One-to-Many
        modelBuilder.Entity<User>()
            .HasOne(u => u.Tenant)
            .WithMany()
            .HasForeignKey(u => u.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tenant - Candidate: One-to-Many
        modelBuilder.Entity<Candidate>()
            .HasOne(c => c.Tenant)
            .WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Candidate - User: One-to-One
        modelBuilder.Entity<User>()
            .HasOne(u => u.Candidate)
            .WithOne(c => c.User)
            .HasForeignKey<User>(u => u.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        // User constraints
        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .HasMaxLength(255)
            .IsRequired();

        modelBuilder.Entity<User>()
           .Property(u => u.PasswordHash)
           .HasMaxLength(255)
           .IsRequired();

// Email must be unique
modelBuilder.Entity<User>()
    .HasIndex(u => u.Email)
    .IsUnique();

// Candidate constraints
modelBuilder.Entity<Candidate>()
    .Property(c => c.FullName)
    .HasMaxLength(150)
    .IsRequired();

modelBuilder.Entity<Candidate>()
    .Property(c => c.Gender)
    .HasMaxLength(30)
    .IsRequired();

modelBuilder.Entity<Candidate>()
    .Property(c => c.Location)
    .HasMaxLength(150)
    .IsRequired();

modelBuilder.Entity<Candidate>()
    .Property(c => c.Education)
    .HasMaxLength(150)
    .IsRequired();

// Tenant constraints
modelBuilder.Entity<Tenant>()
    .Property(t => t.Name)
    .HasMaxLength(150)
    .IsRequired();

modelBuilder.Entity<Tenant>()
    .Property(t => t.InvitationCodeHash)
    .HasMaxLength(64)
    .IsRequired();


// Candidate search indexes
modelBuilder.Entity<Candidate>()
    .HasIndex(c => new { c.TenantId, c.CreatedAt });

modelBuilder.Entity<Candidate>()
    .HasIndex(c => new { c.TenantId, c.LastLoginAt });

modelBuilder.Entity<Candidate>()
    .HasIndex(c => new { c.TenantId, c.DateOfBirth }); 
    }
}