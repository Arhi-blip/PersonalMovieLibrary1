using PersonalMovieLibrary.ViewModels;
using System.Windows;

namespace PersonalMovieLibrary.Views;

public partial class RegistrationWindow : Window
{
    public RegistrationWindow()
    {
        InitializeComponent();
        var viewModel = new RegistrationViewModel();
        viewModel.LoginSucceeded += OpenMainWindow;
        DataContext = viewModel;
    }

    // Представление выполняет только переход после события об успешном входе.
    private void OpenMainWindow(string username, int userId, bool isAdmin)
    {
        var mainWindow = new PersonalMovieLibrary.MainWindow(username, userId, isAdmin);
        mainWindow.Show();
        Close();
    }
}
