using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using PRK2.Models;

namespace PRK2.Services {
    public static class JsonService {
        private static string path = Path.Combine(
            System.AppDomain.CurrentDomain.BaseDirectory,
            "Data",
            "topics.json"
        );

        private static string rootPath = Path.Combine(
            System.AppDomain.CurrentDomain.BaseDirectory,
            "Data",
            "root_topic.json"
        );

        private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        // Завантаження
        public static List<Topic> LoadTopics()
        {
            if (!File.Exists(path))
                return new List<Topic>();

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<Topic>>(json);
        }

        // ЗБЕРЕЖЕННЯ
        public static void SaveTopics(List<Topic> topics)
        {
            string json = JsonSerializer.Serialize(topics, jsonOptions);
            File.WriteAllText(path, json);
        }

        public static Topic LoadRootTopic()
        {
            if (!File.Exists(rootPath))
                return CreateDefaultRootTopic();

            string json = File.ReadAllText(rootPath);
            Topic topic = JsonSerializer.Deserialize<Topic>(json);

            if (topic == null)
                return CreateDefaultRootTopic();

            if (topic.Subtopics == null)
                topic.Subtopics = new List<Topic>();

            return topic;
        }

        public static void SaveRootTopic(Topic topic)
        {
            string json = JsonSerializer.Serialize(topic, jsonOptions);
            File.WriteAllText(rootPath, json);
        }

        private static Topic CreateDefaultRootTopic()
        {
            return new Topic
            {
                TitleUk = "Дискретна математика",
                TitleEn = "Discrete Mathematics",
                DescriptionUk = "Дискретна математика вивчає скінченні структури та алгоритми.",
                DescriptionEn = "Discrete mathematics studies finite structures and algorithms.",
                ExampleUk = "",
                ExampleEn = "",
                Subtopics = new List<Topic>()
            };
        }
    }
}