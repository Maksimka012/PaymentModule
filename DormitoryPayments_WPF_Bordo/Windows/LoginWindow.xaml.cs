using System.Windows;
using DormitoryPayments.Desktop.Services;

namespace DormitoryPayments.Desktop.Windows;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private async void LoginBtn_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        LoginBtn.IsEnabled = false;
        LoginBtn.Content = "Вход...";

        try
        {
            ApiClient.Instance.ConfigureBaseUrl(ApiUrlBox.Text);
            await ApiClient.Instance.LoginAsync(LoginBox.Text.Trim(), PasswordBox.Password);

            var main = new MainWindow();
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            LoginBtn.IsEnabled = true;
            LoginBtn.Content = "Войти в систему";
        }
    }
}
