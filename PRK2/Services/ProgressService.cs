using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using PRK2.Models;

namespace PRK2.Services {
    public static class ProgressService {
        private static string ProgressFolder =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Progress");

        /// <summary>
        /// Only registered users keep progress between sessions.
        /// Guests always start from scratch.
        /// </summary>
        public static bool CanPersistProgress(User user)
        {
            return user != null
                && user.IsRegistered
                && !string.IsNullOrWhiteSpace(user.Login);
        }

        public static List<string> Load(User user)
        {
            if (!CanPersistProgress(user))
                return new List<string>(App.GuestSessionProgress);

            string path = GetPath(user.Login);

            if (!File.Exists(path))
                return new List<string>();

            string json = File.ReadAllText(path);
            List<string> data = JsonSerializer.Deserialize<List<string>>(json);

            if (data == null)
                return new List<string>();

            return data;
        }

        public static void Save(User user, List<string> completed)
        {
            if (!CanPersistProgress(user))
            {
                App.GuestSessionProgress = completed == null
                    ? new List<string>()
                    : new List<string>(completed);
                return;
            }

            if (!Directory.Exists(ProgressFolder))
                Directory.CreateDirectory(ProgressFolder);

            string path = GetPath(user.Login);

            string json = JsonSerializer.Serialize(completed, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(path, json);
        }

        private static string GetPath(string login)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                login = login.Replace(c, '_');

            return Path.Combine(ProgressFolder, "progress_" + login + ".json");
        }
    }
}
