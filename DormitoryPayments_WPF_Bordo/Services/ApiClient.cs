using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DormitoryPayments.Desktop.Services;

public class ApiClient
{
    public static ApiClient Instance { get; } = new();

    private HttpClient _http;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public string BaseUrl { get; private set; } = "https://localhost:7215";
    public string? Token { get; private set; }
    public LoginResponse? CurrentUser { get; private set; }

    private ApiClient()
    {
        _http = BuildHttpClient(BaseUrl);
    }

    private static HttpClient BuildHttpClient(string baseUrl)
    {
        // Разрешаем локальный dev-сертификат ASP.NET Core (localhost)
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        return new HttpClient(handler) { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
    }

    public void ConfigureBaseUrl(string baseUrl)
    {
        BaseUrl = baseUrl.Trim().TrimEnd('/');
        _http = BuildHttpClient(BaseUrl);
        if (!string.IsNullOrWhiteSpace(Token))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
    }

    public void Logout()
    {
        Token = null;
        CurrentUser = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<LoginResponse> LoginAsync(string login, string password)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", new { login, password });
        if (!resp.IsSuccessStatusCode)
            throw new Exception(await ReadErrorAsync(resp));

        var data = await resp.Content.ReadFromJsonAsync<LoginResponse>(JsonOpts)
                   ?? throw new Exception("Пустой ответ от сервера.");
        Token = data.Token;
        CurrentUser = data;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        return data;
    }

    public Task<List<TariffItem>> GetTariffsAsync() => GetAsync<List<TariffItem>>("api/tariffs");
    public Task<List<ResidentItem>> GetResidentsAsync() => GetAsync<List<ResidentItem>>("api/residents");
    public Task<List<BalanceItem>> GetDebtorsAsync() => GetAsync<List<BalanceItem>>("api/residents/debtors");
    public Task<BalanceItem> GetResidentBalanceAsync(uint residentId) => GetAsync<BalanceItem>($"api/residents/{residentId}/balance");
    public Task<List<ChargeItem>> GetChargesAsync() => GetAsync<List<ChargeItem>>("api/charges");
    public Task<List<ChargeItem>> GetChargesByResidentAsync(uint residentId) => GetAsync<List<ChargeItem>>($"api/charges/resident/{residentId}");
    public Task<List<PaymentItem>> GetPaymentsAsync() => GetAsync<List<PaymentItem>>("api/payments");
    public Task<List<PaymentItem>> GetUnverifiedPaymentsAsync() => GetAsync<List<PaymentItem>>("api/payments/unverified");
    public Task<List<PaymentItem>> GetPaymentsByResidentAsync(uint residentId) => GetAsync<List<PaymentItem>>($"api/payments/resident/{residentId}");
    public Task<List<UserItem>> GetUsersAsync() => GetAsync<List<UserItem>>("api/users");

    public async Task UpdateResidentAsync(uint id, uint tariffId, string? benefitDoc)
    {
        var resp = await _http.PutAsJsonAsync($"api/residents/{id}", new { tariffId, benefitDoc });
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
    }

    public async Task CreateChargeAsync(uint residentId, uint tariffId, string periodStart, string periodEnd, string dueDate)
    {
        var resp = await _http.PostAsJsonAsync("api/charges", new
        {
            residentId,
            tariffId,
            periodStart,
            periodEnd,
            dueDate,
            createdByUserId = CurrentUser?.IdUser
        });
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
    }

    public async Task CreatePaymentAsync(uint residentId, ulong? chargeId, decimal amount, string recipient, string purpose, string receiptNumber, string receiptUrl)
    {
        var resp = await _http.PostAsJsonAsync("api/payments", new
        {
            residentId,
            chargeId,
            amount,
            serviceRecipient = recipient,
            paymentPurpose = purpose,
            receiptNumber,
            receiptUrl
        });
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
    }

    public async Task VerifyPaymentAsync(ulong paymentId)
    {
        var req = new HttpRequestMessage(HttpMethod.Patch, $"api/payments/{paymentId}/verify")
        {
            Content = JsonContent.Create(new { isVerified = true, verifiedByUserId = CurrentUser?.IdUser })
        };
        var resp = await _http.SendAsync(req);
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
    }

    public async Task CreateTariffAsync(string categoryName, decimal rentAmount, decimal utilitiesAmount, string billingUnit)
    {
        var resp = await _http.PostAsJsonAsync("api/tariffs", new
        {
            residentType = billingUnit == "day" ? "part_time" : "full_time",
            categoryName,
            billingUnit,
            rentAmount,
            utilitiesAmount,
            validFrom = DateTime.Today.ToString("yyyy-MM-dd")
        });
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
    }

    public async Task UpdateUserRoleAsync(string idUser, uint roleId, uint? residentId, bool isActive)
    {
        var resp = await _http.PutAsJsonAsync($"api/users/{Uri.EscapeDataString(idUser)}", new { roleId, residentId, isActive });
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
    }

    public async Task<SyncUsersResponse> SyncUsersAsync()
    {
        var resp = await _http.PostAsync("api/users/sync", null);
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
        return await resp.Content.ReadFromJsonAsync<SyncUsersResponse>(JsonOpts) ?? new(0, 0, 0);
    }

    private async Task<T> GetAsync<T>(string url)
    {
        var resp = await _http.GetAsync(url);
        if (!resp.IsSuccessStatusCode) throw new Exception(await ReadErrorAsync(resp));
        return (await resp.Content.ReadFromJsonAsync<T>(JsonOpts))!;
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage resp)
    {
        var text = await resp.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(text) ? $"Ошибка HTTP {(int)resp.StatusCode}" : text.Trim('"');
    }
}

public record LoginResponse(string Token, DateTime ExpiresAt, string IdUser, string Role, uint? ResidentId, string? FullName, string? Position);
public record TariffItem(uint Id, string ResidentType, string CategoryName, string BillingUnit, decimal RentAmount, decimal UtilitiesAmount, decimal TotalAmount, bool IsFree);
public record ResidentItem(uint Id, uint TariffId, string TariffName, decimal TariffTotal, string? BenefitDoc);
public record BalanceItem(uint ResidentId, string? IdUser, uint TariffId, string CategoryName, decimal TotalCharged, decimal TotalPaidVerified, decimal Balance);
public record ChargeItem(ulong Id, uint ResidentId, uint TariffId, string PeriodStart, string PeriodEnd, ushort? DaysCount, decimal RentAmount, decimal UtilitiesAmount, decimal TotalAmount, string DueDate);
public record PaymentItem(ulong Id, uint ResidentId, ulong? ChargeId, decimal Amount, string? ServiceRecipient, string? PaymentPurpose, string? ReceiptNumber, string? ReceiptUrl, bool IsVerified, string? VerifiedByUserId);
public record UserItem(string IdUser, uint RoleId, string RoleCode, string RoleName, uint? ResidentId, bool IsActive);
public record SyncUsersResponse(int TotalReceived, int Added, int Skipped);
