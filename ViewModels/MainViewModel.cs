using PersonalMovieLibrary.Data;
using PersonalMovieLibrary.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;

namespace PersonalMovieLibrary.ViewModels;

// Управляет каталогом и библиотекой. Не создаёт и не закрывает окна
public class MainViewModel : INotifyPropertyChanged
{
    private readonly DatabaseService _db = new();
    private readonly int _userId;
    private string _username;
    private bool _isAdmin;
    private Movie? _selectedMovie;
    private LibraryMovie? _selectedLibraryMovie;
    private string _searchText = "";
    private string _message = "Выбери фильм и добавь его в свою библиотеку.";
    private string _newMovieName = "";
    private string _newMovieYear = "";
    private string _newMovieGenre = "";
    private string _newMovieDirector = "";
    private string _newMoviePoster = "";

    public string WelcomeMessage => _isAdmin ? $"Привет, {_username}! (администратор)" : $"Привет, {_username}!";
    public bool IsAdmin { get => _isAdmin; private set { _isAdmin = value; OnPropertyChanged(); OnPropertyChanged(nameof(WelcomeMessage)); } }
    public ObservableCollection<Movie> Movies { get; } = new();
    public ObservableCollection<LibraryMovie> MyLibrary { get; } = new();
    public ICollectionView FilteredMovies { get; }
    public Movie? SelectedMovie { get => _selectedMovie; set { _selectedMovie = value; OnPropertyChanged(); } }
    public LibraryMovie? SelectedLibraryMovie { get => _selectedLibraryMovie; set { _selectedLibraryMovie = value; OnPropertyChanged(); } }
    public string SearchText { get => _searchText; set { _searchText = value; OnPropertyChanged(); FilteredMovies.Refresh(); } }
    public string Message { get => _message; set { _message = value; OnPropertyChanged(); } }
    public string NewMovieName { get => _newMovieName; set { _newMovieName = value; OnPropertyChanged(); } }
    public string NewMovieYear { get => _newMovieYear; set { _newMovieYear = value; OnPropertyChanged(); } }
    public string NewMovieGenre { get => _newMovieGenre; set { _newMovieGenre = value; OnPropertyChanged(); } }
    public string NewMovieDirector { get => _newMovieDirector; set { _newMovieDirector = value; OnPropertyChanged(); } }
    public string NewMoviePoster { get => _newMoviePoster; set { _newMoviePoster = value; OnPropertyChanged(); } }

    public ICommand AddToLibraryCommand { get; }
    public ICommand RemoveFromLibraryCommand { get; }
    public ICommand MarkWatchedCommand { get; }
    public ICommand MarkUnwatchedCommand { get; }
    public ICommand SaveRatingCommand { get; }
    public ICommand AddCatalogMovieCommand { get; }
    public ICommand DeleteCatalogMovieCommand { get; }
    public ICommand OpenLibraryCommand { get; }
    public ICommand OpenAdminCommand { get; }
    public event Action? LibraryRequested;
    public event Action? AdminRequested;

    public MainViewModel(string username, int userId, bool isAdmin)
    {
        _username = username; _userId = userId; _isAdmin = isAdmin;
        _db.InitializeDatabase();
        LoadMovies();
        foreach (var movie in _db.GetMyLibrary(_userId)) MyLibrary.Add(movie);
        FilteredMovies = CollectionViewSource.GetDefaultView(Movies);
        FilteredMovies.Filter = FilterMovie;
        AddToLibraryCommand = new RelayCommand(_ => AddMovie(), _ => SelectedMovie != null);
        RemoveFromLibraryCommand = new RelayCommand(_ => RemoveMovie(), _ => SelectedLibraryMovie != null);
        MarkWatchedCommand = new RelayCommand(_ => SetStatus(true), _ => SelectedLibraryMovie != null);
        MarkUnwatchedCommand = new RelayCommand(_ => SetStatus(false), _ => SelectedLibraryMovie != null);
        SaveRatingCommand = new RelayCommand(_ => SaveRating(), _ => SelectedLibraryMovie != null);
        AddCatalogMovieCommand = new RelayCommand(_ => AddCatalogMovie(), _ => IsAdmin);
        DeleteCatalogMovieCommand = new RelayCommand(_ => DeleteCatalogMovie(), _ => IsAdmin && SelectedMovie != null);
        OpenLibraryCommand = new RelayCommand(_ => OpenLibrary());
        OpenAdminCommand = new RelayCommand(_ => OpenAdmin(), _ => IsAdmin);
        SelectedMovie = Movies.FirstOrDefault();
    }

    // Загружает каталог из базы и рассчитывает средние оценки для карточек
    private void LoadMovies()
    {
        Movies.Clear();
        foreach (var movie in _db.GetMovies()) Movies.Add(movie);
    }

    private bool FilterMovie(object item)
    {
        if (item is not Movie movie) return false;
        if (string.IsNullOrWhiteSpace(SearchText)) return true;
        string query = SearchText.Trim();
        return movie.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) || movie.Genre.Contains(query, StringComparison.CurrentCultureIgnoreCase) || movie.Director.Contains(query, StringComparison.CurrentCultureIgnoreCase) || movie.Year.ToString().Contains(query);
    }

    private void AddMovie()
    {
        if (SelectedMovie == null) return;
        if (MyLibrary.Any(m => m.MovieId == SelectedMovie.Id)) { Message = "Этот фильм уже есть в библиотеке."; return; }
        _db.AddToMyLibrary(SelectedMovie.Id, _userId);
        var added = _db.GetMyLibrary(_userId).First(m => m.MovieId == SelectedMovie.Id);
        MyLibrary.Add(added); SelectedLibraryMovie = added; Message = "Фильм добавлен в библиотеку.";
    }

    private void RemoveMovie()
    {
        if (SelectedLibraryMovie == null) return;
        _db.RemoveFromMyLibrary(SelectedLibraryMovie.MovieId, _userId); MyLibrary.Remove(SelectedLibraryMovie); SelectedLibraryMovie = null; Message = "Фильм удалён из библиотеки.";
    }

    private void SetStatus(bool watched)
    {
        if (SelectedLibraryMovie == null) return;
        _db.UpdateMovieStatus(SelectedLibraryMovie.MovieId, watched, _userId); SelectedLibraryMovie.IsWatched = watched; Message = "Статус просмотра сохранён.";
    }

    private void SaveRating()
    {
        if (SelectedLibraryMovie == null) return;
        _db.UpdateMovieRating(SelectedLibraryMovie.MovieId, SelectedLibraryMovie.Rating, _userId);
        int ratedMovieId = SelectedLibraryMovie.MovieId;
        LoadMovies();
        SelectedMovie = Movies.FirstOrDefault(m => m.Id == ratedMovieId);
        Message = "Оценка сохранена.";
    }

    // Добавляет фильм в общий каталог команда доступна только администратору
    private void AddCatalogMovie()
    {
        if (!IsAdmin) return;
        if (string.IsNullOrWhiteSpace(NewMovieName) || !int.TryParse(NewMovieYear, out int year) || year < 1888 || year > DateTime.Now.Year + 5 || string.IsNullOrWhiteSpace(NewMovieGenre) || string.IsNullOrWhiteSpace(NewMovieDirector)) { Message = "Заполни название, корректный год, жанр и режиссёра."; return; }
        var movie = new Movie { Name = NewMovieName.Trim(), Year = year, Genre = NewMovieGenre.Trim(), Director = NewMovieDirector.Trim(), PosterUrl = NewMoviePoster.Trim() };
        _db.AddMovie(movie); LoadMovies(); SelectedMovie = Movies.FirstOrDefault(m => m.Name == movie.Name);
        NewMovieName = NewMovieYear = NewMovieGenre = NewMovieDirector = NewMoviePoster = ""; Message = "Фильм добавлен в общий каталог.";
    }

    // Удаляет фильм из общего каталога cвязанные записи в личных библиотеках также удаляются
    private void DeleteCatalogMovie()
    {
        if (!IsAdmin || SelectedMovie == null) return;
        int id = SelectedMovie.Id; _db.DeleteMovie(id); Movies.Remove(SelectedMovie);
        foreach (var item in MyLibrary.Where(m => m.MovieId == id).ToList()) MyLibrary.Remove(item);
        SelectedMovie = Movies.FirstOrDefault(); Message = "Фильм удалён из каталога.";
    }

    public void OpenLibrary() => LibraryRequested?.Invoke();

    // Сообщает представлению что администратор запросил открыть окно управления каталогом
    public void OpenAdmin()
    {
        if (IsAdmin) AdminRequested?.Invoke();
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
