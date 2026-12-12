using System;
using System.ComponentModel.DataAnnotations;

namespace API.DTOs;

/// <summary>Данные для создания или обновления тарифа на проживание в общежитии.</summary>
public class TariffCreateUpdateDto
{
    /// <summary>Тип проживающего: full_time (очник), part_time (заочник) или external (не студент).</summary>
    [Required]
    public string ResidentType { get; set; } = "full_time";

    /// <summary>Полное название тарифной или льготной категории (например, «Без категории», «Участники СВО»).</summary>
    [Required, MaxLength(255)]
    public string CategoryName { get; set; } = null!;

    /// <summary>Единица расчета: month (помесячно) или day (посуточно, для заочников).</summary>
    [Required]
    public string BillingUnit { get; set; } = "month";

    /// <summary>Стоимость найма (или базового посуточного тарифа), в рублях. Если 0 и коммунальные 0 — проживание бесплатное.</summary>
    [Range(0, 100000)]
    public decimal RentAmount { get; set; }

    /// <summary>Стоимость коммунальных услуг, в рублях. Итоговая сумма рассчитывается автоматически как RentAmount + UtilitiesAmount.</summary>
    [Range(0, 100000)]
    public decimal UtilitiesAmount { get; set; }

    /// <summary>Дата начала действия тарифа по приказу техникума (формат ГГГГ-ММ-ДД).</summary>
    public DateOnly ValidFrom { get; set; }

    /// <summary>Дата окончания действия тарифа (null, если тариф действует бессрочно).</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Дополнительное примечание (например, «Только комнаты 102 и 121»).</summary>
    [MaxLength(255)]
    public string? Note { get; set; }
}

/// <summary>Данные для привязки пользователя из внешнего API (Общей БД) к модулю оплаты.</summary>
public class UserCreateDto
{
    /// <summary>Уникальный строковый ID пользователя из внешней БД/API (например, stud_12 для студента или empl_4 для сотрудника).</summary>
    [Required, MaxLength(64)]
    public string IdUser { get; set; } = null!;

    /// <summary>ID роли доступа из таблицы roles: 1 — Администратор, 3 — Бухгалтер, 5 — Студент.</summary>
    public uint RoleId { get; set; }

    /// <summary>ID карточки жильца из таблицы residents (указывается только для студентов; для админа и бухгалтера — null).</summary>
    public uint? ResidentId { get; set; }

    /// <summary>Признак активности учетной записи в модуле оплаты (true — активна, false — отключена).</summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>Данные для изменения роли, статуса активности или привязки пользователя к жильцу.</summary>
public class UserUpdateDto
{
    /// <summary>Новый ID роли доступа (1 — admin, 3 — accountant, 5 — student).</summary>
    public uint RoleId { get; set; }

    /// <summary>ID карточки жильца (или null для сотрудников).</summary>
    public uint? ResidentId { get; set; }

    /// <summary>Активна ли учетная запись (true/false).</summary>
    public bool IsActive { get; set; }
}

/// <summary>Данные для создания или редактирования финансовой карточки жильца (профиль ФИО/комната берется из внешнего API).</summary>
public class ResidentCreateUpdateDto
{
    /// <summary>ID текущего тарифа/льготы из справочника tariffs (1..13).</summary>
    public uint TariffId { get; set; }

    /// <summary>Реквизиты документа-основания льготы или приказа на старосту этажа (null, если без льготы).</summary>
    [MaxLength(255)]
    public string? BenefitDoc { get; set; }

    /// <summary>Дата и время последней синхронизации с внешним API (если не указана — подставляется текущее время).</summary>
    public DateTime? SyncedAt { get; set; }
}

/// <summary>
/// Запрос на выставление счета за период.
/// Поддерживает выставление нескольких счетов за один месяц с разными тарифами (например, 1–15 по льготе и 16–30 без льготы).
/// </summary>
public class ChargeCreateDto
{
    /// <summary>ID жильца из таблицы residents, которому выставляется счет.</summary>
    public uint ResidentId { get; set; }

    /// <summary>ID тарифа из таблицы tariffs, действующего именно на указанный интервал дат.</summary>
    public uint TariffId { get; set; }

    /// <summary>Дата начала оплачиваемого периода включительно (например, 2026-11-01).</summary>
    public DateOnly PeriodStart { get; set; }

    /// <summary>Дата окончания оплачиваемого периода включительно (например, 2026-11-15).</summary>
    public DateOnly PeriodEnd { get; set; }

    /// <summary>Крайний срок оплаты счета (например, 2026-11-25).</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>Внешний id_user бухгалтера, сформировавшего начисление (например, empl_4). Может быть null.</summary>
    [MaxLength(64)]
    public string? CreatedByUserId { get; set; }
}

/// <summary>Данные для регистрации оплаты и загрузки чека студентом или бухгалтером.</summary>
public class PaymentCreateDto
{
    /// <summary>ID жильца из таблицы residents, за которого внесена оплата.</summary>
    public uint ResidentId { get; set; }

    /// <summary>Необязательный ID конкретного счета из charges (null — если оплата авансом или за несколько счетов сразу).</summary>
    public ulong? ChargeId { get; set; }

    /// <summary>Сумма платежа по квитанции, в рублях (строго больше 0).</summary>
    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    /// <summary>Графа «Получатель услуги» из чека (ФИО студента).</summary>
    [MaxLength(255)]
    public string? ServiceRecipient { get; set; }

    /// <summary>Назначение платежа в формате «Плата за общежитие за Иванова Ивана Ивановича, группа ИСП-23-1».</summary>
    [MaxLength(300)]
    public string? PaymentPurpose { get; set; }

    /// <summary>Номер банковского чека / транзакции.</summary>
    [MaxLength(100)]
    public string? ReceiptNumber { get; set; }

    /// <summary>Ссылка или путь к загруженному изображению/PDF чека.</summary>
    [MaxLength(500)]
    public string? ReceiptUrl { get; set; }
}

/// <summary>Запрос бухгалтера на подтверждение или отклонение проверки чека.</summary>
public class PaymentVerifyDto
{
    /// <summary>Статус проверки: true — чек подтвержден и засчитывается в баланс, false — проверка снята.</summary>
    public bool IsVerified { get; set; }

    /// <summary>Внешний id_user бухгалтера, проверившего чек (например, empl_4).</summary>
    [MaxLength(64)]
    public string? VerifiedByUserId { get; set; }
}
