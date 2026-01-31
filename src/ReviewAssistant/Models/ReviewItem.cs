using System.ComponentModel;

namespace ReviewAssistant.Models
{
    public enum Side
    {
        None,
        Left,
        Right
    }

    public class ReviewItem : INotifyPropertyChanged
    {
        private bool _adopt;
        private string _myComment;
        private Side _side;

        public string FilePath { get; set; } // repository-relative, e.g. /Source/.../Foo.cs
        public int Line { get; set; } // 1-based
        public string CopilotFinding { get; set; }

        public bool Adopt
        {
            get => _adopt;
            set { _adopt = value; OnPropertyChanged(nameof(Adopt)); }
        }

        public string MyComment
        {
            get => _myComment;
            set { _myComment = value; OnPropertyChanged(nameof(MyComment)); }
        }

        public Side Side
        {
            get => _side;
            set { _side = value; OnPropertyChanged(nameof(Side)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}