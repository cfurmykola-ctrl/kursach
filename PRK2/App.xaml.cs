using System.Collections.Generic;
using System.Windows;
using PRK2.Models;
using PRK2.Services;

namespace PRK2 {
    public partial class App : Application {
        public static User CurrentUser = new User
        {
            Login = "guest",
            Password = "",
            IsRegistered = false
        };

        public static string Language = "UA";
        public static List<string> GuestSessionProgress = new List<string>();

        public static void ResetGuestSessionProgress()
        {
            GuestSessionProgress = new List<string>();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            SettingsService.Load();
        }
    }
}