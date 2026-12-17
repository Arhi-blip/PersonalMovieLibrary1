using PersonalMovieLibrary.ViewModels;
using System.Windows;

namespace PersonalMovieLibrary.Views;

public partial class LibraryWindow : Window
{
    public LibraryWindow(MainViewModel mainViewModel)
    {
        InitializeComponent();
        DataContext = new LibraryViewModel(mainViewModel);
    }
}
