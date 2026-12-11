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
    public uint ResidentId { get; set; }

    /// <summary>
    /// ID пользователя из внешней БД/API (напр. stud_12, empl_4)
    /// </summary>
    [Column("id_user")]
    [StringLength(64)]
    public string? IdUser { get; set; }

    /// <summary>
    /// Текущая категория/тариф жильца
    /// </summary>
    [Column("tariff_id")]
    public uint TariffId { get; set; }

    [Column("category_name")]
    [StringLength(255)]
    public string CategoryName { get; set; } = null!;

    [Column("total_charged")]
    [Precision(33, 2)]
    public decimal TotalCharged { get; set; }

    [Column("total_paid_verified")]
    [Precision(32, 2)]
    public decimal TotalPaidVerified { get; set; }

    [Column("balance")]
    [Precision(34, 2)]
    public decimal Balance { get; set; }
}
