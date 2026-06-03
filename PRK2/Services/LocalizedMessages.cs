using System.Windows;

namespace PRK2.Services {
    public static class LocalizedMessages {
        public static string Get(string key)
        {
            string text = Application.Current.TryFindResource(key) as string;

            if (string.IsNullOrEmpty(text))
                return key;

            return text;
        }

        public static void Show(string messageKey, string titleKey = "NotificationTitle")
        {
            MessageBox.Show(Get(messageKey), Get(titleKey));
        }
    }
}
