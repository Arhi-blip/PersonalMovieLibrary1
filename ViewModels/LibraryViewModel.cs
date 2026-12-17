using PersonalMovieLibrary.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;

namespace PersonalMovieLibrary.ViewModels;

// Управляет поиском, фильтрами и кнопками личной библиотеки.
public class LibraryViewModel : INotifyPropertyChanged
{
    private readonly MainViewModel _main;
    private string _searchText = "";
    private string _selectedStatus = "Все фильмы";
    private int _selectedRating;
    private string _message = "Выбери фильм, чтобы изменить его.";

    public ObservableCollection<LibraryMovie> MyLibrary => _main.MyLibrary;
    public ICollectionView FilteredLibrary { get; }
    public ObservableCollection<string> StatusOptions { get; } = new() { "Все фильмы", "Просмотренные", "Не просмотренные" };
    public ObservableCollection<int> RatingOptions { get; } = new(Enumerable.Range(0, 11));

    public LibraryMovie? SelectedLibraryMovie
    {
        get => _main.SelectedLibraryMovie;
        set
        {
            _main.SelectedLibraryMovie = value;
            if (value != null) SelectedRating = value.Rating;
            OnPropertyChanged();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set { _searchText = value; OnPropertyChanged(); FilteredLibrary.Refresh(); }
    }

    public string SelectedStatus
    {
        get => _selectedStatus;
        set { _selectedStatus = value; OnPropertyChanged(); FilteredLibrary.Refresh(); }
    }

    public int SelectedRating
    {
        get => _selectedRating;
        set { _selectedRating = value; OnPropertyChanged(); }
    }

    public string Message { get => _message; set { _message = value; OnPropertyChanged(); } }

    public ICommand MarkWatchedCommand { get; }
    public ICommand MarkUnwatchedCommand { get; }
    public ICommand SaveRatingCommand { get; }
    public ICommand RemoveFromLibraryCommand { get; }

    public LibraryViewModel(MainViewModel mainViewModel)
    {
        _main = mainViewModel;
        FilteredLibrary = CollectionViewSource.GetDefaultView(MyLibrary);
        FilteredLibrary.Filter = FilterMovie;
        MarkWatchedCommand = new RelayCommand(_ => ChangeStatus(true));
        MarkUnwatchedCommand = new RelayCommand(_ => ChangeStatus(false));
        SaveRatingCommand = new RelayCommand(_ => SaveRating());
        RemoveFromLibraryCommand = new RelayCommand(_ => RemoveMovie());
    }

    // Фильтрует фильмы по тексту поиска и выбранному статусу просмотра
    private bool FilterMovie(object item)
    {
        if (item is not LibraryMovie movie) return false;
        string query = SearchText.Trim();
        bool textMatches = query == "" || movie.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || movie.Genre.Contains(query, StringComparison.CurrentCultureIgnoreCase);
        bool statusMatches = SelectedStatus switch
        {
            "Просмотренные" => movie.IsWatched,
            "Не просмотренные" => !movie.IsWatched,
            _ => true
        };
        return textMatches && statusMatches;
    }

    private void ChangeStatus(bool watched)
    {
        if (SelectedLibraryMovie == null) { Message = "Сначала выбери фильм."; return; }
        if (watched) _main.MarkWatchedCommand.Execute(null);
        else _main.MarkUnwatchedCommand.Execute(null);
        Message = "Статус сохранён.";
        FilteredLibrary.Refresh();
    }

    private void SaveRating()
    {
        if (SelectedLibraryMovie == null) { Message = "Сначала выбери фильм."; return; }
        SelectedLibraryMovie.Rating = SelectedRating;
        _main.SaveRatingCommand.Execute(null);
        Message = "Оценка сохранена.";
    }

    private void RemoveMovie()
    {
        if (SelectedLibraryMovie == null) { Message = "Сначала выбери фильм."; return; }
        _main.RemoveFromLibraryCommand.Execute(null);
        Message = "Фильм удалён из библиотеки.";
        FilteredLibrary.Refresh();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
