using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    public partial class RegisterPage : Page
    {
        public RegisterPage()
        {
            InitializeComponent();
            Loaded += (_, _) => LoginInput.Focus();
        }

        private async void Register_Click(object sender, RoutedEventArgs e) => await RegisterAsync();

        private async void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) await RegisterAsync();
        }

        private async Task RegisterAsync()
        {
            if (!RegisterBtn.IsEnabled) return;
            ErrorText.Visibility = Visibility.Collapsed;

            string login = LoginInput.Text.Trim();
            string password = PasswordInput.Password;

            // Проверки на стороне клиента (сервер проверяет то же самое ещё раз)
            if (login.Length == 0) { ShowError("Введите логин"); return; }
            if (password.Length < 6) { ShowError("Пароль должен содержать не менее 6 символов"); return; }
            if (password != RepeatInput.Password) { ShowError("Пароли не совпадают"); return; }

            string name = string.IsNullOrWhiteSpace(NameInput.Text) ? login : NameInput.Text;

            RegisterBtn.IsEnabled = false;
            try
            {
                // Пароль уходит на сервер, а там хешируется (PasswordHasher) — в БД открытого пароля нет
                await ApiClient.RegisterAsync(name, login, password);
                await ApiClient.LoginAsync(login, password); // сразу входим
                Ui.Toast("Регистрация прошла успешно");
                Nav.Reset(new CatalogPage());
            }
            catch (ApiException ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                RegisterBtn.IsEnabled = true;
            }
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorText.Visibility = Visibility.Visible;
        }

        private void ToLogin_Click(object sender, RoutedEventArgs e) => Nav.Reset(new AuthPage());
    }
}
