using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("users")]
[Index("RoleId", Name = "idx_users_role")]
[Index("Login", Name = "login", IsUnique = true)]
[Index("ResidentId", Name = "uq_users_resident", IsUnique = true)]
public partial class User
{
    [Key]
    [Column("id")]
    public uint Id { get; set; }

    [Column("login")]
    [StringLength(64)]
    public string Login { get; set; } = null!;

    [Column("password_hash")]
    [StringLength(255)]
    public string PasswordHash { get; set; } = null!;

    [Column("full_name")]
    [StringLength(255)]
    public string FullName { get; set; } = null!;

    [Column("role_id")]
    public uint RoleId { get; set; }

    /// <summary>
    /// Заполнено только для роли student (связь с карточкой жильца)
    /// </summary>
    [Column("resident_id")]
    public uint? ResidentId { get; set; }

    [Required]
    [Column("is_active")]
    public bool? IsActive { get; set; }

    [Column("created_at", TypeName = "timestamp")]
    public DateTime? CreatedAt { get; set; }

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<Charge> Charges { get; set; } = new List<Charge>();

    [InverseProperty("VerifiedByUser")]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [ForeignKey("ResidentId")]
    [InverseProperty("User")]
    public virtual Resident? Resident { get; set; }

    [ForeignKey("RoleId")]
    [InverseProperty("Users")]
    public virtual Role Role { get; set; } = null!;
}
