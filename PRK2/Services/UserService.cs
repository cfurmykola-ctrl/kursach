using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using PRK2.Models;

namespace PRK2.Services {
    public static class UserService {
        private static readonly string path = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Data",
            "users.json"
        );

        public static List<User> LoadUsers()
        {
            EnsureFileExists();

            string json = File.ReadAllText(path);
            List<User> users = JsonSerializer.Deserialize<List<User>>(json);

            if (users == null)
                return new List<User>();

            return users;
        }

        public static void SaveUsers(List<User> users)
        {
            string folder = Path.GetDirectoryName(path);

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string json = JsonSerializer.Serialize(users, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(path, json);
        }

        public static User Login(string login, string password)
        {
            List<User> users = LoadUsers();

            return users.FirstOrDefault(u =>
                u.Login == login &&
                u.Password == password);
        }

        public static bool Register(string login, string password)
        {
            List<User> users = LoadUsers();

            bool exists = users.Any(u => u.Login == login);

            if (exists)
                return false;

            users.Add(new User
            {
                Login = login,
                Password = password,
                IsRegistered = true
            });

            SaveUsers(users);

            return true;
        }

        private static void EnsureFileExists()
        {
            string folder = Path.GetDirectoryName(path);

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            if (!File.Exists(path))
                File.WriteAllText(path, "[]");
        }
    }
}
