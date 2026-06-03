using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using PRK2.Models;
using PRK2.Services;

namespace PRK2.ViewModels {
    public class MainViewModel : INotifyPropertyChanged {
        public ObservableCollection<Topic> Topics { get; set; }
        public ObservableCollection<Topic> FilteredTopics { get; set; }
        public Topic RootTopic { get; private set; }

        private Topic selectedTopic;

        public Topic SelectedTopic
        {
            get { return selectedTopic; }
            set
            {
                selectedTopic = value;

                if (selectedTopic != null)
                {
                    EditTitle = selectedTopic.Title;
                    EditDescription = selectedTopic.Description;
                    EditExample = selectedTopic.Example;
                }

                OnPropertyChanged(nameof(SelectedTopic));
            }
        }

        private string searchText;

        public string SearchText
        {
            get { return searchText; }
            set
            {
                searchText = value;
                OnPropertyChanged(nameof(SearchText));
                FilterTopics();
            }
        }

        private string editTitle;

        public string EditTitle
        {
            get { return editTitle; }
            set
            {
                editTitle = value;
                OnPropertyChanged(nameof(EditTitle));
            }
        }

        private string editDescription;

        public string EditDescription
        {
            get { return editDescription; }
            set
            {
                editDescription = value;
                OnPropertyChanged(nameof(EditDescription));
            }
        }

        private string editExample;

        public string EditExample
        {
            get { return editExample; }
            set
            {
                editExample = value;
                OnPropertyChanged(nameof(EditExample));
            }
        }

        public MainViewModel()
        {
            Topics = new ObservableCollection<Topic>();
            FilteredTopics = new ObservableCollection<Topic>();
            LoadData();
        }

        private void LoadData()
        {
            RootTopic = JsonService.LoadRootTopic();

            List<Topic> data = JsonService.LoadTopics();

            Topics.Clear();

            foreach (Topic topic in data)
                Topics.Add(topic);

            FilterTopics();
        }

        public bool IsRootTopic(Topic topic)
        {
            return topic != null && ReferenceEquals(topic, RootTopic);
        }

        public void FilterTopics()
        {
            FilteredTopics.Clear();

            if (string.IsNullOrWhiteSpace(SearchText))
            {
                foreach (Topic topic in Topics)
                    FilteredTopics.Add(topic);
            }
            else
            {
                string text = SearchText.ToLower();

                foreach (Topic topic in Topics)
                {
                    if (ContainsTopic(topic, text))
                        FilteredTopics.Add(topic);
                }
            }

            OnPropertyChanged(nameof(FilteredTopics));
        }

        private bool ContainsTopic(Topic topic, string text)
        {
            if (topic.Title != null && topic.Title.ToLower().Contains(text))
                return true;

            if (topic.Description != null && topic.Description.ToLower().Contains(text))
                return true;

            if (topic.Subtopics != null)
            {
                foreach (Topic subtopic in topic.Subtopics)
                {
                    if (ContainsTopic(subtopic, text))
                        return true;
                }
            }

            return false;
        }

        public void AddTopic(string title)
        {
            if (!string.IsNullOrWhiteSpace(title))
            {
                Topics.Add(new Topic
                {
                    TitleUk = title,
                    TitleEn = title,
                    DescriptionUk = "Новий опис",
                    DescriptionEn = "New description",
                    ExampleUk = "Новий приклад використання",
                    ExampleEn = "New usage example",
                    Subtopics = new List<Topic>()
                });

                Save();
                FilterTopics();
            }
        }

        public void AddSubtopic(Topic parentTopic, string title)
        {
            if (parentTopic != null && IsRootTopic(parentTopic))
                return;

            if (parentTopic != null && !string.IsNullOrWhiteSpace(title))
            {
                if (parentTopic.Subtopics == null)
                    parentTopic.Subtopics = new List<Topic>();

                parentTopic.Subtopics.Add(new Topic
                {
                    TitleUk = title,
                    TitleEn = title,
                    DescriptionUk = "Новий опис підтеми",
                    DescriptionEn = "New subtopic description",
                    ExampleUk = "Новий приклад підтеми",
                    ExampleEn = "New subtopic example",
                    Subtopics = new List<Topic>()
                });

                Save();
                FilterTopics();
            }
        }

        public void SaveEdit()
        {
            if (SelectedTopic == null)
                return;

            if (App.Language == "EN")
            {
                SelectedTopic.TitleEn = EditTitle;
                SelectedTopic.DescriptionEn = EditDescription;
                SelectedTopic.ExampleEn = EditExample;
            }
            else
            {
                SelectedTopic.TitleUk = EditTitle;
                SelectedTopic.DescriptionUk = EditDescription;
                SelectedTopic.ExampleUk = EditExample;
            }

            SelectedTopic.RefreshLanguage();

            if (IsRootTopic(SelectedTopic))
                JsonService.SaveRootTopic(RootTopic);
            else
                Save();

            FilterTopics();
        }

        public void DeleteTopic(Topic topic)
        {
            if (topic == null || IsRootTopic(topic))
                return;

            if (Topics.Contains(topic))
            {
                Topics.Remove(topic);
            }
            else
            {
                foreach (Topic parent in Topics)
                {
                    if (RemoveFromSubtopics(parent, topic))
                        break;
                }
            }

            Save();
            FilterTopics();

            SelectedTopic = null;
            EditTitle = "";
            EditDescription = "";
            EditExample = "";
        }

        private bool RemoveFromSubtopics(Topic parent, Topic topic)
        {
            if (parent.Subtopics == null)
                return false;

            if (parent.Subtopics.Contains(topic))
            {
                parent.Subtopics.Remove(topic);
                return true;
            }

            foreach (Topic subtopic in parent.Subtopics)
            {
                if (RemoveFromSubtopics(subtopic, topic))
                    return true;
            }

            return false;
        }

        public void RefreshLanguage()
        {
            if (RootTopic != null)
                RootTopic.RefreshLanguage();

            foreach (Topic topic in Topics)
                topic.RefreshLanguage();

            if (SelectedTopic != null)
            {
                EditTitle = SelectedTopic.Title;
                EditDescription = SelectedTopic.Description;
                EditExample = SelectedTopic.Example;
            }

            FilterTopics();
        }

        private void Save()
        {
            JsonService.SaveTopics(Topics.ToList());
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string name)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
    }
}