using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("housing_queue")]
[Index("TariffId", Name = "fk_queue_tariff")]
[Index("Status", "PriorityLevel", "SubmittedAt", Name = "idx_queue_order")]
public partial class HousingQueue
{
    [Key]
    [Column("id")]
    public uint Id { get; set; }

    /// <summary>
    /// ID из Общей базы студентов
    /// </summary>
    [Column("external_student_id")]
    [StringLength(64)]
    public string ExternalStudentId { get; set; } = null!;

    [Column("full_name")]
    [StringLength(255)]
    public string FullName { get; set; } = null!;

    [Column("student_group")]
    [StringLength(50)]
    public string? StudentGroup { get; set; }

    /// <summary>
    /// Пол (для подселения в 3-местную комнату)
    /// </summary>
    [Column("gender", TypeName = "enum('M','F')")]
    public string Gender { get; set; } = null!;

    [Column("phone")]
    [StringLength(30)]
    public string? Phone { get; set; }

    /// <summary>
    /// Категория/льгота из таблицы tariffs
    /// </summary>
    [Column("tariff_id")]
    public uint TariffId { get; set; }

    /// <summary>
    /// 1 — льготники, 2 — общие очники, 3 — заочники/прочие
    /// </summary>
    [Column("priority_level")]
    public byte PriorityLevel { get; set; }

    /// <summary>
    /// 1 — иногородний (нет регистрации в г. Пермь)
    /// </summary>
    [Required]
    [Column("is_nonresident")]
    public bool? IsNonresident { get; set; }

    /// <summary>
    /// 1 — есть паспорт, флюорография (&lt;=10 мес.), фото 3х4
    /// </summary>
    [Column("docs_ready")]
    public bool DocsReady { get; set; }

    [Column("status", TypeName = "enum('waiting','invited','settled','cancelled')")]
    public string Status { get; set; } = null!;

    /// <summary>
    /// Дата и время подачи заявки
    /// </summary>
    [Column("submitted_at", TypeName = "datetime")]
    public DateTime SubmittedAt { get; set; }

    [ForeignKey("TariffId")]
    [InverseProperty("HousingQueues")]
    public virtual Tariff Tariff { get; set; } = null!;
}
