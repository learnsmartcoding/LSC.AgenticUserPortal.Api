using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LSC.AgenticUserPortal.Api.Entities;

[Index("IsActive", Name = "IX_UserProfiles_IsActive")]
[Index("LastName", Name = "IX_UserProfiles_LastName")]
[Index("Email", Name = "UQ_UserProfiles_Email", IsUnique = true)]
public partial class UserProfile
{
    [Key]
    public int Id { get; set; }

    [StringLength(150)]
    public string FirstName { get; set; } = null!;

    [StringLength(150)]
    public string LastName { get; set; } = null!;

    [StringLength(255)]
    public string Email { get; set; } = null!;

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
