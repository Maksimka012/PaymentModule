using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("roles")]
[Index("Code", Name = "uq_roles_code", IsUnique = true)]
public partial class Role
{
    [Key]
    [Column("id")]
    public uint Id { get; set; }

    /// <summary>
    /// Системный код роли
    /// </summary>
    [Column("code")]
    [StringLength(30)]
    public string Code { get; set; } = null!;

    /// <summary>
    /// Название роли
    /// </summary>
    [Column("name")]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    [Column("description")]
    [StringLength(255)]
    public string? Description { get; set; }

    [InverseProperty("Role")]
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
