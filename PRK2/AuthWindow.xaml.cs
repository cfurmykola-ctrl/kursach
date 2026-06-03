using System.Windows;
using System.Windows.Controls;
using PRK2.Models;
using PRK2.Services;

namespace PRK2 {
    public partial class AuthWindow : Window {
        private string lastErrorKey;

        public AuthWindow()
        {
            InitializeComponent();

            SettingsService.Load();

            var settings = SettingsService.CurrentSettings as AppSettings;
            if (settings != null && settings.Language == "UA")
                LanguageBox.SelectedIndex = 0;
            else
                LanguageBox.SelectedIndex = 1;
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrWhiteSpace(login))
            {
                ShowError("ErrorEmptyLogin");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("ErrorEmptyPassword");
                return;
            }

            User user = UserService.Login(login, password);

            if (user == null)
            {
                ShowError("ErrorWrongUser");
                return;
            }

            ClearError();
            App.ResetGuestSessionProgress();
            App.CurrentUser = user;

            OpenMainWindow();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrWhiteSpace(login))
            {
                ShowError("ErrorEmptyLogin");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("ErrorEmptyPassword");
                return;
            }

            bool result = UserService.Register(login, password);

            if (!result)
            {
                ShowError("UserExists");
                return;
            }

            App.CurrentUser = new User
            {
                Login = login,
                Password = password,
                IsRegistered = true
            };

            ClearError();
            App.ResetGuestSessionProgress();
            LocalizedMessages.Show("RegisterSuccess");
            OpenMainWindow();
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            ClearError();

            App.CurrentUser = new User
            {
                Login = "guest",
                Password = "",
                IsRegistered = false
            };

            App.ResetGuestSessionProgress();
            OpenMainWindow();
        }

        private void ShowError(string resourceKey)
        {
            lastErrorKey = resourceKey;
            ErrorText.Text = LocalizedMessages.Get(resourceKey);
        }

        private void ClearError()
        {
            lastErrorKey = null;
            ErrorText.Text = "";
        }

        private void OpenMainWindow()
        {
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
            Close();
        }

        private void Language_Changed(object sender, SelectionChangedEventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;

            if (comboBox == null || comboBox.SelectedIndex < 0)
                return;

            if (comboBox.SelectedIndex == 0)
                SettingsService.ChangeLanguage("UA");
            else
                SettingsService.ChangeLanguage("EN");

            if (!string.IsNullOrWhiteSpace(lastErrorKey))
                ErrorText.Text = LocalizedMessages.Get(lastErrorKey);
        }
    }
}
