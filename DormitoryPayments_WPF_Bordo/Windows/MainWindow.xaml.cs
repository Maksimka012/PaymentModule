using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using DormitoryPayments.Desktop.Services;

namespace DormitoryPayments.Desktop.Windows;

public partial class MainWindow : Window
{
    private string _activeSection = "Residents";
    private List<TariffItem> _tariffs = new();
    private List<ResidentOption> _residentOptions = new();

    public MainWindow()
    {
        InitializeComponent();
        SetupRoleVisibility();
        Loaded += async (_, _) => await LoadCurrentSectionAsync();
    }

    private void SetupRoleVisibility()
    {
        var u = ApiClient.Instance.CurrentUser!;
        if (!string.IsNullOrWhiteSpace(u.FullName))
            NameDirectory.RegisterUser(u.IdUser, u.FullName);

        UserNameText.Text = NameDirectory.GetUserName(u.IdUser, u.ResidentId);
        var roleRu = u.Role switch
        {
            "admin" => "Администратор",
            "accountant" => "Бухгалтер",
            "student" => "Студент",
            _ => u.Role
        };
        UserRoleText.Text = roleRu;

        bool isStudent = u.Role == "student";
        bool isAdmin = u.Role == "admin";

        NavStudentHome.Visibility = isStudent ? Visibility.Visible : Visibility.Collapsed;
        NavStudentPay.Visibility = isStudent ? Visibility.Visible : Visibility.Collapsed;

        NavResidents.Visibility = !isStudent ? Visibility.Visible : Visibility.Collapsed;
        NavCharges.Visibility = !isStudent ? Visibility.Visible : Visibility.Collapsed;
        NavPayments.Visibility = !isStudent ? Visibility.Visible : Visibility.Collapsed;
        NavUsers.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

        _activeSection = isStudent ? "StudentHome" : "Residents";
        ShowPanel(_activeSection);
    }

    private void ShowPanel(string name)
    {
        PanelStudentHome.Visibility = name == "StudentHome" ? Visibility.Visible : Visibility.Collapsed;
        PanelStudentPay.Visibility = name == "StudentPay" ? Visibility.Visible : Visibility.Collapsed;
        PanelResidents.Visibility = name == "Residents" ? Visibility.Visible : Visibility.Collapsed;
        PanelCharges.Visibility = name == "Charges" ? Visibility.Visible : Visibility.Collapsed;
        PanelPayments.Visibility = name == "Payments" ? Visibility.Visible : Visibility.Collapsed;
        PanelTariffs.Visibility = name == "Tariffs" ? Visibility.Visible : Visibility.Collapsed;
        PanelUsers.Visibility = name == "Users" ? Visibility.Visible : Visibility.Collapsed;

        var normalStyle = (Style)FindResource("NavButton");
        var activeStyle = (Style)FindResource("NavButtonActive");

        NavStudentHome.Style = name == "StudentHome" ? activeStyle : normalStyle;
        NavStudentPay.Style = name == "StudentPay" ? activeStyle : normalStyle;
        NavResidents.Style = name == "Residents" ? activeStyle : normalStyle;
        NavCharges.Style = name == "Charges" ? activeStyle : normalStyle;
        NavPayments.Style = name == "Payments" ? activeStyle : normalStyle;
        NavTariffs.Style = name == "Tariffs" ? activeStyle : normalStyle;
        NavUsers.Style = name == "Users" ? activeStyle : normalStyle;
    }

    private async void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            _activeSection = tag;
            ShowPanel(tag);
            await LoadCurrentSectionAsync();
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadCurrentSectionAsync();

    private string ResolveTariffName(uint tariffId) =>
        _tariffs.FirstOrDefault(t => t.Id == tariffId)?.CategoryName ?? $"Тариф №{tariffId}";

    private async Task EnsureLookupsLoadedAsync()
    {
        if (_tariffs.Count == 0)
        {
            _tariffs = await ApiClient.Instance.GetTariffsAsync();
            EditResidentTariffCombo.ItemsSource = _tariffs;
            ChgTariffCombo.ItemsSource = _tariffs;
            if (_tariffs.Count > 0)
            {
                EditResidentTariffCombo.SelectedIndex = 0;
                ChgTariffCombo.SelectedIndex = 0;
            }
        }

        if (ApiClient.Instance.CurrentUser?.Role != "student" && _residentOptions.Count == 0)
        {
            var residents = await ApiClient.Instance.GetResidentsAsync();
            _residentOptions = residents
                .Select(r => new ResidentOption(r.Id, NameDirectory.GetResidentName(r.Id)))
                .ToList();
            ChgResidentCombo.ItemsSource = _residentOptions;
            if (_residentOptions.Count > 0)
                ChgResidentCombo.SelectedIndex = 0;
        }
    }

    private async Task LoadCurrentSectionAsync()
    {
        try
        {
            await EnsureLookupsLoadedAsync();

            switch (_activeSection)
            {
                case "StudentHome":
                    var rid = ApiClient.Instance.CurrentUser!.ResidentId;
                    if (rid.HasValue)
                    {
                        var bal = await ApiClient.Instance.GetResidentBalanceAsync(rid.Value);
                        StudSubtitleText.Text = NameDirectory.GetResidentName(rid.Value);
                        StudBalanceText.Text = bal.Balance > 0 ? $"Долг {bal.Balance:N2} ₽" : $"{bal.Balance:N2} ₽";
                        StudChargedText.Text = $"{bal.TotalCharged:N2} ₽";
                        StudTariffText.Text = bal.CategoryName;
                        StudentChargesGrid.ItemsSource = await ApiClient.Instance.GetChargesByResidentAsync(rid.Value);
                    }
                    break;

                case "StudentPay":
                    var ridPay = ApiClient.Instance.CurrentUser!.ResidentId;
                    if (ridPay.HasValue)
                    {
                        var payments = await ApiClient.Instance.GetPaymentsByResidentAsync(ridPay.Value);
                        StudentPaymentsGrid.ItemsSource = payments.Select(p => new PaymentRow(
                            p.Id,
                            string.IsNullOrWhiteSpace(p.ServiceRecipient) ? NameDirectory.GetResidentName(p.ResidentId) : p.ServiceRecipient,
                            p.Amount,
                            p.ReceiptNumber ?? "—",
                            p.IsVerified ? "Подтверждён" : "На проверке",
                            p.PaymentPurpose ?? "—")).ToList();
                    }
                    break;

                case "Residents":
                    if (OnlyDebtorsCheck.IsChecked == true)
                    {
                        var debtors = await ApiClient.Instance.GetDebtorsAsync();
                        ResidentsGrid.ItemsSource = debtors
                            .Select(d => new ResidentRow(
                                d.ResidentId,
                                NameDirectory.GetResidentName(d.ResidentId),
                                d.CategoryName,
                                d.Balance,
                                "Задолженность"))
                            .ToList();
                    }
                    else
                    {
                        var residents = await ApiClient.Instance.GetResidentsAsync();
                        ResidentsGrid.ItemsSource = residents
                            .Select(r => new ResidentRow(
                                r.Id,
                                NameDirectory.GetResidentName(r.Id),
                                r.TariffName,
                                r.TariffTotal,
                                string.IsNullOrWhiteSpace(r.BenefitDoc) ? "—" : r.BenefitDoc))
                            .ToList();
                        _residentOptions = residents
                            .Select(r => new ResidentOption(r.Id, NameDirectory.GetResidentName(r.Id)))
                            .ToList();
                        ChgResidentCombo.ItemsSource = _residentOptions;
                        if (_residentOptions.Count > 0 && ChgResidentCombo.SelectedIndex < 0)
                            ChgResidentCombo.SelectedIndex = 0;
                    }
                    break;

                case "Charges":
                    var charges = await ApiClient.Instance.GetChargesAsync();
                    ChargesGrid.ItemsSource = charges.Select(c => new ChargeRow(
                        c.Id,
                        NameDirectory.GetResidentName(c.ResidentId),
                        ResolveTariffName(c.TariffId),
                        c.PeriodStart,
                        c.PeriodEnd,
                        c.DaysCount,
                        c.TotalAmount,
                        c.DueDate)).ToList();
                    break;

                case "Payments":
                    var list = OnlyUnverifiedCheck.IsChecked == true
                        ? await ApiClient.Instance.GetUnverifiedPaymentsAsync()
                        : await ApiClient.Instance.GetPaymentsAsync();
                    foreach (var p in list)
                        if (!string.IsNullOrWhiteSpace(p.ServiceRecipient))
                            NameDirectory.RegisterResident(p.ResidentId, p.ServiceRecipient);

                    PaymentsGrid.ItemsSource = list.Select(p => new PaymentRow(
                        p.Id,
                        string.IsNullOrWhiteSpace(p.ServiceRecipient) ? NameDirectory.GetResidentName(p.ResidentId) : p.ServiceRecipient,
                        p.Amount,
                        p.ReceiptNumber ?? "—",
                        p.IsVerified ? "Подтверждён" : "На проверке",
                        p.PaymentPurpose ?? "—")).ToList();
                    break;

                case "Tariffs":
                    _tariffs = await ApiClient.Instance.GetTariffsAsync();
                    TariffsGrid.ItemsSource = _tariffs.Select(t => new TariffRow(
                        t.Id,
                        t.CategoryName,
                        t.RentAmount,
                        t.UtilitiesAmount,
                        t.TotalAmount,
                        t.BillingUnit == "day" ? "Сутки" : "Месяц")).ToList();
                    break;

                case "Users":
                    var users = await ApiClient.Instance.GetUsersAsync();
                    UsersGrid.ItemsSource = users.Select(u => new UserRow(
                        NameDirectory.GetUserName(u.IdUser, u.ResidentId),
                        u.IdUser,
                        string.IsNullOrWhiteSpace(u.RoleName) ? u.RoleCode : u.RoleName,
                        u.IsActive ? "Активен" : "Отключён")).ToList();
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка API", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void OnlyDebtors_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) await LoadCurrentSectionAsync();
    }

    private async void OnlyUnverified_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) await LoadCurrentSectionAsync();
    }

    private async void UpdateResidentTariff_Click(object sender, RoutedEventArgs e)
    {
        if (ResidentsGrid.SelectedItem is not ResidentRow res || EditResidentTariffCombo.SelectedItem is not TariffItem t)
        {
            MessageBox.Show("Выберите жильца в таблице и тариф.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await ApiClient.Instance.UpdateResidentAsync(res.Id, t.Id, string.IsNullOrWhiteSpace(EditResidentDocBox.Text) ? null : EditResidentDocBox.Text.Trim());
            MessageBox.Show($"Тариф для {res.ResidentName} обновлен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadCurrentSectionAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void CreateCharge_Click(object sender, RoutedEventArgs e)
    {
        if (ChgResidentCombo.SelectedItem is not ResidentOption res || ChgTariffCombo.SelectedItem is not TariffItem t)
        {
            MessageBox.Show("Выберите жильца и тариф.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            await ApiClient.Instance.CreateChargeAsync(res.Id, t.Id, ChgStartBox.Text.Trim(), ChgEndBox.Text.Trim(), ChgDueBox.Text.Trim());
            MessageBox.Show("Счет успешно выставлен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadCurrentSectionAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void VerifyPayment_Click(object sender, RoutedEventArgs e)
    {
        if (PaymentsGrid.SelectedItem is not PaymentRow p)
        {
            MessageBox.Show("Выберите чек в таблице.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            await ApiClient.Instance.VerifyPaymentAsync(p.Id);
            MessageBox.Show($"Чек №{p.ReceiptNumber} подтвержден.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadCurrentSectionAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void SendPayment_Click(object sender, RoutedEventArgs e)
    {
        var rid = ApiClient.Instance.CurrentUser?.ResidentId;
        if (!rid.HasValue || !decimal.TryParse(PayAmountBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var amt))
        {
            MessageBox.Show("Проверьте сумму оплаты.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            await ApiClient.Instance.CreatePaymentAsync(rid.Value, null, amt,
                NameDirectory.GetResidentName(rid.Value),
                PayPurposeBox.Text.Trim(), PayReceiptNumBox.Text.Trim(), PayReceiptUrlBox.Text.Trim());
            MessageBox.Show("Чек отправлен на проверку бухгалтеру.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadCurrentSectionAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void SyncUsers_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var res = await ApiClient.Instance.SyncUsersAsync();
            MessageBox.Show($"Синхронизация завершена: добавлено {res.Added}, пропущено {res.Skipped}.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadCurrentSectionAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void LogoutBtn_Click(object sender, RoutedEventArgs e)
    {
        ApiClient.Instance.Logout();
        new LoginWindow().Show();
        Close();
    }
}

public record ResidentOption(uint Id, string DisplayLabel);
public record ResidentRow(uint Id, string ResidentName, string TariffName, decimal Amount, string BenefitDoc);
public record ChargeRow(ulong Id, string ResidentLabel, string TariffName, string PeriodStart, string PeriodEnd, ushort? DaysCount, decimal TotalAmount, string DueDate);
public record PaymentRow(ulong Id, string RecipientLabel, decimal Amount, string ReceiptNumber, string StatusText, string PaymentPurpose);
public record TariffRow(uint Id, string CategoryName, decimal RentAmount, decimal UtilitiesAmount, decimal TotalAmount, string BillingUnitLabel);
public record UserRow(string FullName, string IdUser, string RoleName, string ActiveLabel);
