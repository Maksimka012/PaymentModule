using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("residents")]
[Index("TariffId", Name = "idx_residents_tariff")]
public partial class Resident
{
    [Key]
    [Column("id")]
    public uint Id { get; set; }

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
    /// Дата последней синхронизации с внешним API
    /// </summary>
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
