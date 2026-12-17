using Microsoft.Data.Sqlite;
using PersonalMovieLibrary.Models;
using System.Security.Cryptography;
using System.Text;

namespace PersonalMovieLibrary.Data;

public class DatabaseService
{
    private readonly string _connectionString = "Data Source=movies.db";

    /// <summary>Создаёт необходимые таблицы и заполняет каталог примерами при первом запуске.</summary>
    public void InitializeDatabase()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Movies (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Year INTEGER NOT NULL,
                Genre TEXT NOT NULL,
                Director TEXT NOT NULL,
                PosterUrl TEXT NOT NULL DEFAULT ''
            );
            CREATE TABLE IF NOT EXISTS MyLibrary (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                MovieId INTEGER NOT NULL,
                UserId INTEGER NOT NULL,
                Rating INTEGER NOT NULL DEFAULT 0 CHECK (Rating BETWEEN 0 AND 10),
                Status INTEGER NOT NULL DEFAULT 0 CHECK (Status IN (0, 1)),
                UNIQUE(UserId, MovieId),
                FOREIGN KEY (MovieId) REFERENCES Movies(Id) ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                IsAdmin INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            """;
        command.ExecuteNonQuery();

        EnsureColumn(connection, "Users", "IsAdmin", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(connection, "Movies", "PosterUrl", "TEXT NOT NULL DEFAULT ''");
        EnsureColumn(connection, "MyLibrary", "UserId", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumn(connection, "MyLibrary", "Rating", "INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(connection, "MyLibrary", "Status", "INTEGER NOT NULL DEFAULT 0");
        SeedAdminIfMissing(connection);
        SeedMoviesIfEmpty(connection);
    }

    /// <summary>Добавляет столбец в старую базу, если его там ещё нет.</summary>
    private static void EnsureColumn(SqliteConnection connection, string table, string column, string definition)
    {
        using var check = connection.CreateCommand();
        check.CommandText = $"PRAGMA table_info({table});";
        bool exists = false;
        using (var reader = check.ExecuteReader())
        {
            while (reader.Read())
                if (reader.GetString(1).Equals(column, StringComparison.OrdinalIgnoreCase)) exists = true;
        }
        if (!exists)
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition};";
            alter.ExecuteNonQuery();
        }
    }

    /// <summary>Создаёт аккаунт и сохраняет не пароль, а его хеш.</summary>
    public bool RegisterUser(string username, string password, out string error)
    {
        error = "";
        username = username.Trim();
        if (username.Length < 3) { error = "Логин должен содержать минимум 3 символа."; return false; }
        if (password.Length < 6) { error = "Пароль должен содержать минимум 6 символов."; return false; }

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Users (Username, PasswordHash) VALUES ($username, $hash);";
        command.Parameters.AddWithValue("$username", username);
        command.Parameters.AddWithValue("$hash", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))));
        try
        {
            command.ExecuteNonQuery();
            return true;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            error = "Такой логин уже зарегистрирован. Выбери другой.";
            return false;
        }
    }

    /// <summary>Проверяет логин и пароль существующего пользователя. Возвращает ID пользователя при успехе.</summary>
    public bool TryLogin(string username, string password, out int userId, out bool isAdmin, out string error)
    {
        userId = 0;
        isAdmin = false;
        error = "";
        username = username.Trim();
        if (username.Length == 0 || password.Length == 0)
        {
            error = "Введи логин и пароль.";
            return false;
        }

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, PasswordHash, IsAdmin FROM Users WHERE Username = $username;";
        command.Parameters.AddWithValue("$username", username);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            error = "Аккаунт не найден. Проверь логин или зарегистрируйся.";
            return false;
        }

        int id = reader.GetInt32(0);
        string savedHash = reader.GetString(1);
        string enteredHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(savedHash), Convert.FromHexString(enteredHash)))
        {
            error = "Неверный пароль.";
            return false;
        }

        userId = id;
        isAdmin = reader.GetInt32(2) == 1;
        return true;
    }

    //Создаёт стандартный администраторский аккаунт, если его ещё нет
    private static void SeedAdminIfMissing(SqliteConnection connection)
    {
        using var check = connection.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM Users WHERE Username = 'admin';";
        if (Convert.ToInt64(check.ExecuteScalar()) > 0)
        {
            using var promote = connection.CreateCommand();
            promote.CommandText = "UPDATE Users SET IsAdmin = 1 WHERE Username = 'admin';";
            promote.ExecuteNonQuery();
            return;
        }

        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("Admin123!")));
        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO Users (Username, PasswordHash, IsAdmin) VALUES ('admin', $hash, 1);";
        insert.Parameters.AddWithValue("$hash", hash);
        insert.ExecuteNonQuery();
    }

    //Добавляет фильм в общий каталог
    public void AddMovie(Movie movie)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Movies (Name, Year, Genre, Director, PosterUrl) VALUES ($name, $year, $genre, $director, $poster);";
        command.Parameters.AddWithValue("$name", movie.Name);
        command.Parameters.AddWithValue("$year", movie.Year);
        command.Parameters.AddWithValue("$genre", movie.Genre);
        command.Parameters.AddWithValue("$director", movie.Director);
        command.Parameters.AddWithValue("$poster", movie.PosterUrl);
        command.ExecuteNonQuery();
    }

    //Удаляет фильм из общего каталога и связанных библиотек
    public void DeleteMovie(int movieId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM MyLibrary WHERE MovieId = $id; DELETE FROM Movies WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", movieId);
        command.ExecuteNonQuery();
    }

    //Возвращает среднюю оценку фильма по оценкам пользователей (нулевые оценки не учитываются)
    public double GetAverageRating(int movieId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT AVG(Rating) FROM MyLibrary WHERE MovieId = $id AND Rating > 0;";
        command.Parameters.AddWithValue("$id", movieId);
        object? value = command.ExecuteScalar();
        return value == null || value == DBNull.Value ? 0 : Convert.ToDouble(value);
    }

    //Добавляет в базу начальный каталог только если он ещё пустой
    private static void SeedMoviesIfEmpty(SqliteConnection connection)
    {
        using var countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Movies;";
        if (Convert.ToInt64(countCommand.ExecuteScalar()) > 0) return;

        string posterBase = "https://images.unsplash.com/";
        var seed = new[]
        {
            new Movie { Name = "Начало", Year = 2010, Genre = "Фантастика", Director = "Кристофер Нолан", PosterUrl = posterBase + "photo-1489599849927-2ee91cede3ba?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Тёмный рыцарь", Year = 2008, Genre = "Боевик", Director = "Кристофер Нолан", PosterUrl = posterBase + "photo-1509347528160-9a9e33742cdb?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Интерстеллар", Year = 2014, Genre = "Фантастика", Director = "Кристофер Нолан", PosterUrl = posterBase + "photo-1446776811953-b23d57bd21aa?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Матрица", Year = 1999, Genre = "Фантастика", Director = "Лана и Лилли Вачовски", PosterUrl = posterBase + "photo-1519608487953-e999c86e7455?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Властелин колец: Братство кольца", Year = 2001, Genre = "Фэнтези", Director = "Питер Джексон", PosterUrl = posterBase + "photo-1518709268805-4e9042af9f23?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Побег из Шоушенка", Year = 1994, Genre = "Драма", Director = "Фрэнк Дарабонт", PosterUrl = posterBase + "photo-1518929458119-e5bf444c30f4?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Форрест Гамп", Year = 1994, Genre = "Драма", Director = "Роберт Земекис", PosterUrl = posterBase + "photo-1478720568477-152d9b164e26?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Паразиты", Year = 2019, Genre = "Триллер", Director = "Пон Джун-хо", PosterUrl = posterBase + "photo-1500530855697-b586d89ba3ee?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Унесённые призраками", Year = 2001, Genre = "Анимация", Director = "Хаяо Миядзаки", PosterUrl = posterBase + "photo-1470252649378-9c29740c9fa8?w=500&auto=format&fit=crop&q=80" },
            new Movie { Name = "Криминальное чтиво", Year = 1994, Genre = "Криминал", Director = "Квентин Тарантино", PosterUrl = posterBase + "photo-1485846234645-a62644f84728?w=500&auto=format&fit=crop&q=80" }
        };

        foreach (var movie in seed)
        {
            using var insert = connection.CreateCommand();
            insert.CommandText = "INSERT INTO Movies (Name, Year, Genre, Director, PosterUrl) VALUES ($n,$y,$g,$d,$p);";
            insert.Parameters.AddWithValue("$n", movie.Name);
            insert.Parameters.AddWithValue("$y", movie.Year);
            insert.Parameters.AddWithValue("$g", movie.Genre);
            insert.Parameters.AddWithValue("$d", movie.Director);
            insert.Parameters.AddWithValue("$p", movie.PosterUrl);
            insert.ExecuteNonQuery();
        }
    }

    //Возвращает весь каталог фильмов отсортированный по названию
    public List<Movie> GetMovies()
    {
        var result = new List<Movie>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT m.Id, m.Name, m.Year, m.Genre, m.Director, m.PosterUrl, (SELECT AVG(Rating) FROM MyLibrary ml WHERE ml.MovieId=m.Id AND ml.Rating > 0) FROM Movies m ORDER BY m.Name COLLATE NOCASE;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(new Movie { Id = reader.GetInt32(0), Name = reader.GetString(1), Year = reader.GetInt32(2), Genre = reader.GetString(3), Director = reader.GetString(4), PosterUrl = reader.GetString(5), AverageRating = reader.IsDBNull(6) ? 0 : reader.GetDouble(6) });
        return result;
    }

    //Загружает библиотеку только указанного пользователя
    public List<LibraryMovie> GetMyLibrary(int userId)
    {
        var result = new List<LibraryMovie>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ml.Id, m.Id, m.Name, m.Year, m.Genre, m.Director, m.PosterUrl, ml.Rating, ml.Status
            FROM MyLibrary ml JOIN Movies m ON m.Id = ml.MovieId WHERE ml.UserId = $userId ORDER BY m.Name COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$userId", userId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            result.Add(new LibraryMovie { Id = reader.GetInt32(0), MovieId = reader.GetInt32(1), Name = reader.GetString(2), Year = reader.GetInt32(3), Genre = reader.GetString(4), Director = reader.GetString(5), PosterUrl = reader.GetString(6), Rating = reader.GetInt32(7), IsWatched = reader.GetInt32(8) == 1 });
        return result;
    }

    //Добавляет фильм в библиотеку конкретного пользователя
    public void AddToMyLibrary(int movieId, int userId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR IGNORE INTO MyLibrary (MovieId, UserId) VALUES ($id, $userId);";
        command.Parameters.AddWithValue("$id", movieId);
        command.Parameters.AddWithValue("$userId", userId);
        command.ExecuteNonQuery();
    }

    //Удаляет фильм только из библиотеки указанного пользователя
    public void RemoveFromMyLibrary(int movieId, int userId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM MyLibrary WHERE MovieId = $id AND UserId = $userId;";
        command.Parameters.AddWithValue("$id", movieId);
        command.Parameters.AddWithValue("$userId", userId);
        command.ExecuteNonQuery();
    }

    //Сохраняет статус просмотра в библиотеке пользователя
    public void UpdateMovieStatus(int movieId, bool watched, int userId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE MyLibrary SET Status=$status WHERE MovieId=$id AND UserId=$userId;";
        command.Parameters.AddWithValue("$status", watched ? 1 : 0);
        command.Parameters.AddWithValue("$id", movieId);
        command.Parameters.AddWithValue("$userId", userId);
        command.ExecuteNonQuery();
    }

    //Сохраняет оценку фильма для выбранного пользователя
    public void UpdateMovieRating(int movieId, int rating, int userId)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE MyLibrary SET Rating=$rating WHERE MovieId=$id AND UserId=$userId;";
        command.Parameters.AddWithValue("$rating", rating);
        command.Parameters.AddWithValue("$id", movieId);
        command.Parameters.AddWithValue("$userId", userId);
        command.ExecuteNonQuery();
    }
}
