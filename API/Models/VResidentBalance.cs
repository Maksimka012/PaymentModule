using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Keyless]
public partial class VResidentBalance
{
    [Column("resident_id")]
    public uint? ResidentId { get; set; }

    /// <summary>
    /// ID из Общей базы (NULL для не-студентов)
    /// </summary>
    [Column("external_student_id")]
    [StringLength(64)]
    public string? ExternalStudentId { get; set; }

    [Column("full_name")]
    [StringLength(255)]
    public string? FullName { get; set; }

    /// <summary>
    /// Например: ХХ-ХХ-Х
    /// </summary>
    [Column("student_group")]
    [StringLength(50)]
    public string? StudentGroup { get; set; }

    /// <summary>
    /// Например: 102, 121, 305
    /// </summary>
    [Column("room_number")]
    [StringLength(20)]
    public string? RoomNumber { get; set; }

    [Column("resident_type", TypeName = "enum('full_time','part_time','external')")]
    public string? ResidentType { get; set; }

    [Column("category_name")]
    [StringLength(255)]
    public string CategoryName { get; set; } = null!;

    [Column("status", TypeName = "enum('active','evicted')")]
    public string? Status { get; set; }

    [Column("total_charged")]
    [Precision(32, 2)]
    public decimal TotalCharged { get; set; }

    [Column("total_paid_verified")]
    [Precision(32, 2)]
    public decimal TotalPaidVerified { get; set; }

    [Column("balance")]
    [Precision(33, 2)]
    public decimal Balance { get; set; }
}
