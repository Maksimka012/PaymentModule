using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace API.Models;

[Table("tariffs")]
[Index("ResidentType", "ValidFrom", "ValidTo", Name = "idx_tariffs_type_dates")]
public partial class Tariff
{
    [Key]
    [Column("id")]
    public uint Id { get; set; }

    /// <summary>
    /// Очник / Заочник / Не студент
    /// </summary>
    [Column("resident_type", TypeName = "enum('full_time','part_time','external')")]
    public string ResidentType { get; set; } = null!;

    [Column("category_name")]
    [StringLength(255)]
    public string CategoryName { get; set; } = null!;

    [Column("billing_unit", TypeName = "enum('month','day')")]
    public string BillingUnit { get; set; } = null!;

    /// <summary>
    /// Плата за наём, руб.
    /// </summary>
    [Column("rent_amount")]
    [Precision(10, 2)]
    public decimal RentAmount { get; set; }

    /// <summary>
    /// Плата за коммун. услуги, руб.
    /// </summary>
    [Column("utilities_amount")]
    [Precision(10, 2)]
    public decimal UtilitiesAmount { get; set; }

    /// <summary>
    /// Итого за период (месяц или сутки), руб.
    /// </summary>
    [Column("total_amount")]
    [Precision(10, 2)]
    public decimal TotalAmount { get; set; }

    [Column("is_free")]
    public bool IsFree { get; set; }

    [Column("valid_from")]
    public DateOnly ValidFrom { get; set; }

    [Column("valid_to")]
    public DateOnly? ValidTo { get; set; }

    [Column("note")]
    [StringLength(255)]
    public string? Note { get; set; }

    [InverseProperty("Tariff")]
    public virtual ICollection<Charge> Charges { get; set; } = new List<Charge>();

    [InverseProperty("Tariff")]
    public virtual ICollection<HousingQueue> HousingQueues { get; set; } = new List<HousingQueue>();

    [InverseProperty("Tariff")]
    public virtual ICollection<Resident> Residents { get; set; } = new List<Resident>();
}
