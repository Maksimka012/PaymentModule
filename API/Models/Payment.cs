using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("payments")]
[Index("ChargeId", Name = "fk_payments_charge")]
[Index("VerifiedByUserId", Name = "fk_payments_verified_by")]
[Index("ResidentId", "PaidAt", Name = "idx_payments_resident_date")]
public partial class Payment
{
    [Key]
    [Column("id")]
    public ulong Id { get; set; }

    [Column("resident_id")]
    public uint ResidentId { get; set; }

    /// <summary>
    /// Необязательная привязка к конкретному начислению
    /// </summary>
    [Column("charge_id")]
    public ulong? ChargeId { get; set; }

    [Column("amount")]
    [Precision(10, 2)]
    public decimal Amount { get; set; }

    [Column("paid_at", TypeName = "datetime")]
    public DateTime PaidAt { get; set; }

    [Column("payment_method", TypeName = "enum('bank_branch','online_bank','sber_qr')")]
    public string PaymentMethod { get; set; } = null!;

    /// <summary>
    /// Графа Получатель услуги (ФИО студента)
    /// </summary>
    [Column("service_recipient")]
    [StringLength(255)]
    public string? ServiceRecipient { get; set; }

    /// <summary>
    /// Назначение: Плата за общежитие за ФИО, группа...
    /// </summary>
    [Column("payment_purpose")]
    [StringLength(300)]
    public string? PaymentPurpose { get; set; }

    [Column("receipt_number")]
    [StringLength(100)]
    public string? ReceiptNumber { get; set; }

    /// <summary>
    /// Ссылка на фото/PDF чека
    /// </summary>
    [Column("receipt_url")]
    [StringLength(500)]
    public string? ReceiptUrl { get; set; }

    /// <summary>
    /// 1 — чек проверен бухгалтерией/заведующим
    /// </summary>
    [Column("is_verified")]
    public bool IsVerified { get; set; }

    /// <summary>
    /// Сотрудник, проверивший чек
    /// </summary>
    [Column("verified_by_user_id")]
    public uint? VerifiedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("ChargeId")]
    [InverseProperty("Payments")]
    public virtual Charge? Charge { get; set; }

    [ForeignKey("ResidentId")]
    [InverseProperty("Payments")]
    public virtual Resident Resident { get; set; } = null!;

    [ForeignKey("VerifiedByUserId")]
    [InverseProperty("Payments")]
    public virtual User? VerifiedByUser { get; set; }
}
