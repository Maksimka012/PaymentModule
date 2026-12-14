namespace DormitoryPayments.Desktop.Services;

/// <summary>
/// Локальный справочник ФИО и групп для отображения вместо сырых ID в WPF-интерфейсе.
/// Автоматически дополняется из платежей (serviceRecipient) и при входе (FullName из внешнего API).
/// Когда появятся внешние GET-эндпоинты списков студентов и сотрудников, достаточно заполнить
/// эти словари один раз при старте через RegisterResident / RegisterUser.
/// </summary>
public static class NameDirectory
{
    private static readonly Dictionary<uint, string> ResidentNames = new()
    {
        [1] = "Иванов Иван Иванович (ИСП-23-1)",
        [2] = "Смирнова Ольга Викторовна (ИСП-24-1)",
        [3] = "Петров Алексей Сергеевич (ИСП-23-2)",
        [4] = "Сидорова Анна Дмитриевна (ПР-24-1)",
        [5] = "Козлов Дмитрий Олегович (З-ИСП-22-1)",
        [6] = "Морозова Елена Павловна (ИСП-23-1)",
    };

    private static readonly Dictionary<string, string> UserNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["empl_1"]  = "Закурин Данил",
        ["empl_4"]  = "Бухгалтер общежития",
        ["stud_11"] = "Иванов Иван Иванович (ИСП-23-1)",
        ["stud_12"] = "Смирнова Ольга Викторовна (ИСП-24-1)",
        ["stud_13"] = "Петров Алексей Сергеевич (ИСП-23-2)",
        ["stud_14"] = "Сидорова Анна Дмитриевна (ПР-24-1)",
        ["stud_15"] = "Козлов Дмитрий Олегович (З-ИСП-22-1)",
        ["stud_16"] = "Морозова Елена Павловна (ИСП-23-1)",
    };

    public static void RegisterResident(uint residentId, string? fullName)
    {
        if (!string.IsNullOrWhiteSpace(fullName))
            ResidentNames[residentId] = fullName.Trim();
    }

    public static void RegisterUser(string idUser, string? fullName)
    {
        if (!string.IsNullOrWhiteSpace(idUser) && !string.IsNullOrWhiteSpace(fullName))
            UserNames[idUser.Trim()] = fullName.Trim();
    }

    public static string GetResidentName(uint residentId) =>
        ResidentNames.TryGetValue(residentId, out var name) ? name : $"Жилец №{residentId}";

    public static string GetUserName(string idUser, uint? residentId = null)
    {
        if (UserNames.TryGetValue(idUser, out var name))
            return name;
        if (residentId.HasValue && ResidentNames.TryGetValue(residentId.Value, out var rName))
            return rName;
        return idUser;
    }
}
