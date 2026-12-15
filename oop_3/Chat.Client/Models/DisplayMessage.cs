using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Chat.Client.Models
{
    public class DisplayMessage : INotifyPropertyChanged
    {
        private string _text = string.Empty;

        public string Id { get; set; } = string.Empty;
        public string Sender { get; set; } = string.Empty;
        public string Time { get; set; } = string.Empty;
        public bool CanModify { get; set; }

        public string Text
        {
            get => _text;
            set
            {
                _text = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}