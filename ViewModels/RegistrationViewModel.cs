using PersonalMovieLibrary.Data;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace PersonalMovieLibrary.ViewModels;

// ViewModel хранит состояние формы и выполняет вход/регистрацию. Окнами не управляет
public class RegistrationViewModel : INotifyPropertyChanged
{
    private readonly DatabaseService _database = new();
    private bool _registrationMode;
    private string _username = "";
    private string _password = "";
    private string _confirmPassword = "";
    private string _errorMessage = "";

    public string Username { get => _username; set { _username = value; OnPropertyChanged(); } }
    public string Password { get => _password; set { _password = value; OnPropertyChanged(); } }
    public string ConfirmPassword { get => _confirmPassword; set { _confirmPassword = value; OnPropertyChanged(); } }
    public string ErrorMessage { get => _errorMessage; set { _errorMessage = value; OnPropertyChanged(); } }
    public string Title => _registrationMode ? "Создание аккаунта" : "Вход в аккаунт";
    public string Description => _registrationMode ? "Создай аккаунт для своей коллекции." : "Войди, чтобы открыть свою коллекцию фильмов.";
    public string MainButtonText => _registrationMode ? "Зарегистрироваться" : "Войти";
    public string SwitchButtonText => _registrationMode ? "Уже есть аккаунт? Войти" : "Нет аккаунта? Зарегистрироваться";
    public bool ConfirmPasswordVisible => _registrationMode;
    public ICommand MainCommand { get; }
    public ICommand SwitchModeCommand { get; }

    // Сообщает представлению, что пользователь успешно вошёл. Само окно здесь не открывается
    public event Action<string, int, bool>? LoginSucceeded;

    public RegistrationViewModel()
    {
        _database.InitializeDatabase();
        MainCommand = new RelayCommand(_ => MainAction());
        SwitchModeCommand = new RelayCommand(_ => SwitchMode());
    }

    private void MainAction()
    {
        ErrorMessage = "";
        if (_registrationMode) Register();
        else Login();
    }

    private void Login()
    {
        if (!_database.TryLogin(Username, Password, out int userId, out bool isAdmin, out string error))
        { ErrorMessage = error; return; }
        LoginSucceeded?.Invoke(Username.Trim(), userId, isAdmin);
    }

    private void Register()
    {
        if (Password != ConfirmPassword) { ErrorMessage = "Пароли не совпадают."; return; }
        if (!_database.RegisterUser(Username, Password, out string error)) { ErrorMessage = error; return; }
        if (!_database.TryLogin(Username, Password, out int userId, out bool isAdmin, out error)) { ErrorMessage = error; return; }
        LoginSucceeded?.Invoke(Username.Trim(), userId, isAdmin);
    }

    private void SwitchMode()
    {
        _registrationMode = !_registrationMode;
        ErrorMessage = "";
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(MainButtonText));
        OnPropertyChanged(nameof(SwitchButtonText));
        OnPropertyChanged(nameof(ConfirmPasswordVisible));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
