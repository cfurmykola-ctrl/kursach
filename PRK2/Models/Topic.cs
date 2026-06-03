using System.Collections.Generic;
using System.ComponentModel;

namespace PRK2.Models {
    public class Topic : INotifyPropertyChanged {
        public string TitleUk { get; set; }
        public string TitleEn { get; set; }
        public string DescriptionUk { get; set; }
        public string DescriptionEn { get; set; }
        public string ExampleUk { get; set; }
        public string ExampleEn { get; set; }

        public List<Topic> Subtopics { get; set; } = new List<Topic>();

        public string Title
        {
            get
            {
                return App.Language == "EN" ? TitleEn : TitleUk;
            }
        }

        public string Description
        {
            get
            {
                return App.Language == "EN" ? DescriptionEn : DescriptionUk;
            }
        }

        public string Example
        {
            get
            {
                return App.Language == "EN" ? ExampleEn : ExampleUk;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public void RefreshLanguage()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(Example));

            if (Subtopics != null)
            {
                foreach (Topic topic in Subtopics)
                    topic.RefreshLanguage();
            }
        }

        protected void OnPropertyChanged(string name)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
    }
}