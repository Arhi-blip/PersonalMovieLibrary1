namespace PersonalMovieLibrary.Models;

// Фильм из общего каталога. Средняя оценка рассчитывается по оценкам пользователей.
public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Year { get; set; }
    public string Genre { get; set; } = "";
    public string Director { get; set; } = "";
    public string PosterUrl { get; set; } = "";
    public double AverageRating { get; set; }
    public string AverageRatingText => AverageRating == 0 ? "Общая оценка: пока нет оценок" : $"Общая оценка: {AverageRating:F1}/10";
    public override string ToString() => $"{Name} ({Year})";
}
