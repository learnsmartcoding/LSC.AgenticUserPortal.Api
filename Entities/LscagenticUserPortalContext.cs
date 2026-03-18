using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace LSC.AgenticUserPortal.Api.Entities;

public partial class LscagenticUserPortalContext : DbContext
{
    public LscagenticUserPortalContext()
    {
    }

    public LscagenticUserPortalContext(DbContextOptions<LscagenticUserPortalContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<UserProfile> UserProfiles { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Roles_CreatedAt");
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_UserProfiles_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_UserProfiles_IsActive");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.Property(e => e.AssignedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_UserRoles_AssignedAt");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles).HasConstraintName("FK_UserRoles_Roles");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoles).HasConstraintName("FK_UserRoles_UserProfiles");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
