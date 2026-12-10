using Npgsql;

namespace LabHomework;

public class Database
{
    private readonly string _connectionString;

    public Database(string connectionString)
    {
        _connectionString = connectionString;
    }

    private NpgsqlConnection Open()
    {
        var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var connection = Open();
        var path = Path.Combine(AppContext.BaseDirectory, "schema.sql");
        using (var command = new NpgsqlCommand(File.ReadAllText(path), connection))
        {
            command.ExecuteNonQuery();
        }

        AddQuestions();
    }

    private void AddQuestions()
    {
        using var connection = Open();
        using (var check = new NpgsqlCommand("SELECT COUNT(*) FROM questions", connection))
        {
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
            {
                return;
            }
        }

        var tests = new (string Name, (string Text, string Correct, string[] Wrong)[] Items)[]
        {
            ("C#", new[]
            {
                ("Какой тип хранит целое число?", "int", new[] { "string", "bool", "double" }),
                ("Какой тип хранит текст?", "string", new[] { "int", "bool", "double" }),
                ("Что хранит bool?", "true/false", new[] { "число", "текст", "массив" }),
                ("Какой оператор сравнивает два значения?", "==", new[] { "=", "=>", "!" }),
                ("Какой цикл повторяет код?", "for", new[] { "if", "switch", "class" }),
                ("Что выводит текст в консоль?", "Console.WriteLine", new[] { "Console.ReadLine", "Math.Round", "File.ReadAllText" }),
                ("Что такое класс?", "шаблон для объектов", new[] { "число", "цикл", "файл" }),
                ("Что делает private?", "доступ только внутри класса", new[] { "удаляет поле", "делает число", "создаёт массив" }),
                ("Что делает return?", "возвращает значение", new[] { "создаёт цикл", "выводит текст", "удаляет переменную" }),
                ("Как объявить массив чисел?", "int[] a", new[] { "array a", "list a", "num a" })
            }),
            ("HTML и CSS", new[]
            {
                ("Какой тег задаёт главный заголовок?", "<h1>", new[] { "<p>", "<div>", "<span>" }),
                ("Какой тег создаёт ссылку?", "<a>", new[] { "<img>", "<p>", "<ul>" }),
                ("Какой атрибут задаёт адрес ссылки?", "href", new[] { "src", "class", "id" }),
                ("Какой тег вставляет картинку?", "<img>", new[] { "<a>", "<h1>", "<table>" }),
                ("Какой атрибут задаёт путь к картинке?", "src", new[] { "href", "alt", "style" }),
                ("Какое свойство меняет цвет текста?", "color", new[] { "margin", "padding", "width" }),
                ("Как выбрать элемент по классу в CSS?", ".name", new[] { "#name", "name", "*name" }),
                ("Как выбрать элемент по id в CSS?", "#name", new[] { ".name", "name", "@name" }),
                ("Что задаёт внутренний отступ?", "padding", new[] { "margin", "border", "color" }),
                ("Какой тег создаёт маркированный список?", "<ul>", new[] { "<ol>", "<li>", "<table>" })
            }),
            ("SQL", new[]
            {
                ("Какая команда выбирает данные?", "SELECT", new[] { "INSERT", "UPDATE", "DELETE" }),
                ("Какая команда фильтрует строки?", "WHERE", new[] { "ORDER BY", "GROUP BY", "JOIN" }),
                ("Какая команда добавляет строку?", "INSERT", new[] { "SELECT", "DELETE", "DROP" }),
                ("Какая команда изменяет данные?", "UPDATE", new[] { "SELECT", "CREATE", "JOIN" }),
                ("Какая команда удаляет строки?", "DELETE", new[] { "INSERT", "ALTER", "SELECT" }),
                ("Что такое PRIMARY KEY?", "уникальный идентификатор строки", new[] { "текстовое поле", "индекс для сортировки", "внешний ключ" }),
                ("Какая команда сортирует результат?", "ORDER BY", new[] { "WHERE", "COUNT", "JOIN" }),
                ("Что считает COUNT(*)?", "количество строк", new[] { "сумму", "среднее", "максимум" }),
                ("Какая команда создаёт таблицу?", "CREATE TABLE", new[] { "MAKE TABLE", "NEW TABLE", "ADD TABLE" }),
                ("Что делает JOIN?", "соединяет таблицы", new[] { "удаляет таблицу", "сортирует", "создаёт базу" })
            })
        };

        foreach (var test in tests)
        {
            for (var i = 0; i < test.Items.Length; i++)
            {
                var item = test.Items[i];
                var options = new List<string>(item.Wrong) { item.Correct };

                for (var j = options.Count - 1; j > 0; j--)
                {
                    var k = Random.Shared.Next(j + 1);
                    (options[j], options[k]) = (options[k], options[j]);
                }

                var position = options.IndexOf(item.Correct) + 1;

                using var command = new NpgsqlCommand(
                    "INSERT INTO questions (test_name, text, option1, option2, option3, option4, correct_option) " +
                    "VALUES (@test, @text, @o1, @o2, @o3, @o4, @correct)", connection);
                command.Parameters.AddWithValue("@test", test.Name);
                command.Parameters.AddWithValue("@text", item.Text);
                command.Parameters.AddWithValue("@o1", options[0]);
                command.Parameters.AddWithValue("@o2", options[1]);
                command.Parameters.AddWithValue("@o3", options[2]);
                command.Parameters.AddWithValue("@o4", options[3]);
                command.Parameters.AddWithValue("@correct", position);
                command.ExecuteNonQuery();
            }
        }
    }

    public int GetUserId(long telegramId, string name)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(
            "INSERT INTO users (telegram_id, name) VALUES (@id, @name) " +
            "ON CONFLICT (telegram_id) DO UPDATE SET name = EXCLUDED.name RETURNING id", connection);
        command.Parameters.AddWithValue("@id", telegramId);
        command.Parameters.AddWithValue("@name", name);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public List<string> GetTests()
    {
        var tests = new List<string>();
        using var connection = Open();
        using var command = new NpgsqlCommand(
            "SELECT DISTINCT test_name FROM questions ORDER BY test_name", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            tests.Add(reader.GetString(0));
        }

        return tests;
    }

    public List<Question> GetQuestions(string testName)
    {
        var questions = new List<Question>();
        using var connection = Open();
        using var command = new NpgsqlCommand(
            "SELECT id, text, option1, option2, option3, option4, correct_option " +
            "FROM questions WHERE test_name = @test ORDER BY id", connection);
        command.Parameters.AddWithValue("@test", testName);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            questions.Add(new Question
            {
                Id = reader.GetInt32(0),
                Text = reader.GetString(1),
                Options = new[]
                {
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5)
                },
                Correct = reader.GetInt32(6)
            });
        }

        return questions;
    }

    public void AddResult(int userId, string testName, int correct, int total)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(
            "INSERT INTO results (user_id, test_name, correct_count, total_count) " +
            "VALUES (@user, @test, @correct, @total)", connection);
        command.Parameters.AddWithValue("@user", userId);
        command.Parameters.AddWithValue("@test", testName);
        command.Parameters.AddWithValue("@correct", correct);
        command.Parameters.AddWithValue("@total", total);
        command.ExecuteNonQuery();
    }

    public List<string> GetHistory(long telegramId)
    {
        var history = new List<string>();
        using var connection = Open();
        using var command = new NpgsqlCommand(
            "SELECT r.test_name, r.correct_count, r.total_count, r.created_at " +
            "FROM results r JOIN users u ON u.id = r.user_id " +
            "WHERE u.telegram_id = @id ORDER BY r.created_at DESC LIMIT 10", connection);
        command.Parameters.AddWithValue("@id", telegramId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            history.Add($"{reader.GetString(0)}: {reader.GetInt32(1)} из {reader.GetInt32(2)} ({reader.GetDateTime(3):dd.MM.yyyy HH:mm})");
        }

        return history;
    }
}

public class Question
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public string[] Options { get; set; } = Array.Empty<string>();
    public int Correct { get; set; }
}
