using System.ComponentModel;

namespace PRK2.Models {
    public class User : INotifyPropertyChanged {
        private string login;
        private string password;
        private bool isRegistered;

        public string Login
        {
            get { return login; }
            set
            {
                login = value;
                OnPropertyChanged(nameof(Login));
            }
        }

        public string Password
        {
            get { return password; }
            set
            {
                password = value;
                OnPropertyChanged(nameof(Password));
            }
        }

        public bool IsRegistered
        {
            get { return isRegistered; }
            set
            {
                isRegistered = value;
                OnPropertyChanged(nameof(IsRegistered));
                OnPropertyChanged(nameof(IsAdmin));
            }
        }

        public bool IsAdmin
        {
            get { return IsRegistered; }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string name)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
    }
}