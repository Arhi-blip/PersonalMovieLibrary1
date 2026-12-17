// Модель фильма, который пользователь добавил в свою библиотеку.
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PersonalMovieLibrary.Models;

public class LibraryMovie : INotifyPropertyChanged
{
    private int _rating;
    private bool _isWatched;

    public int Id { get; set; }
    public int MovieId { get; set; }
    public string Name { get; set; } = "";
    public int Year { get; set; }
    public string Genre { get; set; } = "";
    public string Director { get; set; } = "";
    public string PosterUrl { get; set; } = "";

    public int Rating
    {
        get => _rating;
        set { if (_rating == value) return; _rating = value; OnPropertyChanged(); }
    }

    public bool IsWatched
    {
        get => _isWatched;
        set
        {
            if (_isWatched == value) return;
            _isWatched = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WatchStatus));
        }
    }

    public string WatchStatus => IsWatched ? "Просмотрен" : "Не просмотрен";
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
