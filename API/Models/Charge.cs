using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("charges")]
[Index("CreatedByUserId", Name = "fk_charges_created_by")]
[Index("TariffId", Name = "fk_charges_tariff")]
[Index("DueDate", Name = "idx_charges_due_date")]
[Index("ResidentId", "PeriodStart", Name = "idx_charges_resident_period")]
public partial class Charge
{
    [Key]
    [Column("id")]
    public ulong Id { get; set; }

    [Column("resident_id")]
    public uint ResidentId { get; set; }

    [Column("tariff_id")]
    public uint TariffId { get; set; }

    /// <summary>
    /// Начало периода (1-е число месяца или дата заезда)
    /// </summary>
    [Column("period_start")]
    public DateOnly PeriodStart { get; set; }

    /// <summary>
    /// Конец периода (конец месяца или дата выезда)
    /// </summary>
    [Column("period_end")]
    public DateOnly PeriodEnd { get; set; }

    /// <summary>
    /// Кол-во суток (обязательно для заочников)
    /// </summary>
    [Column("days_count")]
    public ushort? DaysCount { get; set; }

    [Column("rent_amount")]
    [Precision(10, 2)]
    public decimal RentAmount { get; set; }

    [Column("utilities_amount")]
    [Precision(10, 2)]
    public decimal UtilitiesAmount { get; set; }

    [Column("total_amount")]
    [Precision(10, 2)]
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Срок оплаты
    /// </summary>
    [Column("due_date")]
    public DateOnly DueDate { get; set; }

    /// <summary>
    /// Кто сформировал начисление
    /// </summary>
    [Column("created_by_user_id")]
    public uint? CreatedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("Charges")]
    public virtual User? CreatedByUser { get; set; }

    [InverseProperty("Charge")]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [ForeignKey("ResidentId")]
    [InverseProperty("Charges")]
    public virtual Resident Resident { get; set; } = null!;

    [ForeignKey("TariffId")]
    [InverseProperty("Charges")]
    public virtual Tariff Tariff { get; set; } = null!;
}
