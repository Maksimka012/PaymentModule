using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("residents")]
[Index("TariffId", Name = "fk_residents_tariff")]
[Index("Status", Name = "idx_residents_status")]
[Index("ExternalStudentId", Name = "uq_residents_external_id", IsUnique = true)]
public partial class Resident
{
    [Key]
    [Column("id")]
    public uint Id { get; set; }

    /// <summary>
    /// ID из Общей базы (NULL для не-студентов)
    /// </summary>
    [Column("external_student_id")]
    [StringLength(64)]
    public string? ExternalStudentId { get; set; }

    [Column("full_name")]
    [StringLength(255)]
    public string FullName { get; set; } = null!;

    /// <summary>
    /// Например: ХХ-ХХ-Х
    /// </summary>
    [Column("student_group")]
    [StringLength(50)]
    public string? StudentGroup { get; set; }

    [Column("resident_type", TypeName = "enum('full_time','part_time','external')")]
    public string ResidentType { get; set; } = null!;

    /// <summary>
    /// Текущая категория/тариф жильца
    /// </summary>
    [Column("tariff_id")]
    public uint TariffId { get; set; }

    /// <summary>
    /// Документ-основание льготы или приказ на старосту
    /// </summary>
    [Column("benefit_doc")]
    [StringLength(255)]
    public string? BenefitDoc { get; set; }

    /// <summary>
    /// Например: 102, 121, 305
    /// </summary>
    [Column("room_number")]
    [StringLength(20)]
    public string? RoomNumber { get; set; }

    [Column("phone")]
    [StringLength(30)]
    public string? Phone { get; set; }

    [Column("status", TypeName = "enum('active','evicted')")]
    public string Status { get; set; } = null!;

    [Column("synced_at", TypeName = "datetime")]
    public DateTime? SyncedAt { get; set; }

    [Column("created_at", TypeName = "timestamp")]
    public DateTime? CreatedAt { get; set; }

    [InverseProperty("Resident")]
    public virtual ICollection<Charge> Charges { get; set; } = new List<Charge>();

    [InverseProperty("Resident")]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [ForeignKey("TariffId")]
    [InverseProperty("Residents")]
    public virtual Tariff Tariff { get; set; } = null!;

    [InverseProperty("Resident")]
    public virtual User? User { get; set; }
}
