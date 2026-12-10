using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace LabHomework;

public class Bot
{
    private readonly TelegramBotClient _bot;
    private readonly Database _database;
    private readonly Dictionary<long, Session> _sessions = new();

    public Bot(string token, Database database)
    {
        _bot = new TelegramBotClient(token);
        _database = database;
    }

    public void Run()
    {
        var offset = 0;
        Console.WriteLine("Бот запущен");

        while (true)
        {
            Update[] updates;
            try
            {
                updates = _bot.GetUpdates(offset, timeout: 30).GetAwaiter().GetResult();
            }
            catch (Exception error)
            {
                Console.WriteLine("Ошибка получения обновлений: " + error.Message);
                Thread.Sleep(3000);
                continue;
            }

            foreach (var update in updates)
            {
                offset = update.Id + 1;
                try
                {
                    HandleUpdate(update);
                }
                catch (Exception error)
                {
                    Console.WriteLine("Ошибка обработки: " + error.Message);
                }
            }
        }
    }

    private void HandleUpdate(Update update)
    {
        if (update.Message != null && update.Message.Text != null) //соо
        {
            HandleMessage(update.Message);
        }
        else if (update.CallbackQuery != null) //кнопки
        {
            HandleCallback(update.CallbackQuery);
        }
    }

    private void HandleMessage(Message message) //соо
    {
        var chatId = message.Chat.Id;
        var user = message.From!;
        var text = message.Text!;
        var command = text.Split(' ')[0].Split('@')[0].ToLower();

        if (command == "/start")
        {
            _database.GetUserId(user.Id, user.FirstName);
            _bot.SendMessage(chatId, "Привет! Я бот для прохождения тестов\nВыберите действие:", replyMarkup: MainMenu())
                .GetAwaiter().GetResult();
        }
        else if (command == "/help")
        {
            _bot.SendMessage(chatId, "Команды:\n/start - начать\n/tests - список тестов\n/history - результаты")
                .GetAwaiter().GetResult();
        }
        else if (command == "/tests")
        {
            ShowTests(chatId);
        }
        else if (command == "/history")
        {
            ShowHistory(chatId, user.Id);
        }
        else
        {
            _bot.SendMessage(chatId, "Не понял команду. Напишите /help").GetAwaiter().GetResult();
        }
    }

    private void HandleCallback(CallbackQuery query) //кнопки
    {
        var chatId = query.Message!.Chat.Id;
        var data = query.Data ?? "";

        if (data == "tests")
        {
            _bot.AnswerCallbackQuery(query.Id).GetAwaiter().GetResult();
            ShowTests(chatId);
        }
        else if (data == "history")
        {
            _bot.AnswerCallbackQuery(query.Id).GetAwaiter().GetResult();
            ShowHistory(chatId, query.From.Id);
        }
        else if (data.StartsWith("test:"))
        {
            var index = int.Parse(data.Split(':')[1]);
            var tests = _database.GetTests();
            if (index < 0 || index >= tests.Count)
            {
                _bot.AnswerCallbackQuery(query.Id, "Тест не найден").GetAwaiter().GetResult();
                return;
            }

            _bot.AnswerCallbackQuery(query.Id).GetAwaiter().GetResult();
            StartTest(chatId, query.From.Id, query.From.FirstName, tests[index]);
        }
        else if (data.StartsWith("ans:"))
        {
            Answer(query, chatId, data);
        }
        else
        {
            _bot.AnswerCallbackQuery(query.Id).GetAwaiter().GetResult();
        }
    }

    private void StartTest(long chatId, long telegramId, string name, string testName)
    {
        var questions = _database.GetQuestions(testName);
        if (questions.Count == 0)
        {
            _bot.SendMessage(chatId, "В этом тесте нет вопросов.").GetAwaiter().GetResult();
            return;
        }

        ShuffleOptions(questions);

        _sessions[chatId] = new Session
        {
            UserId = _database.GetUserId(telegramId, name),
            TestName = testName,
            Questions = questions,
            Index = 0,
            Correct = 0
        };

        SendQuestion(chatId, _sessions[chatId]);
    }

    private static void ShuffleOptions(List<Question> questions)
    {
        foreach (var question in questions)
        {
            var correct = question.Options[question.Correct - 1];
            question.Options = question.Options.OrderBy(_ => Random.Shared.Next()).ToArray();
            question.Correct = Array.IndexOf(question.Options, correct) + 1;
        }
    }

    private void SendQuestion(long chatId, Session session, int messageId = 0)
    {
        var question = session.Questions[session.Index];
        var buttons = new List<InlineKeyboardButton[]>();
        for (var i = 0; i < question.Options.Length; i++)
        {
            buttons.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData((i + 1) + ". " + question.Options[i], "ans:" + question.Id + ":" + (i + 1))
            });
        }

        var text = "Тест: " + session.TestName +
                   "\nВопрос " + (session.Index + 1) + " из " + session.Questions.Count +
                   "\n\n" + question.Text;
        var keyboard = new InlineKeyboardMarkup(buttons);

        if (messageId == 0)
        {
            _bot.SendMessage(chatId, text, replyMarkup: keyboard).GetAwaiter().GetResult();
        }
        else
        {
            _bot.EditMessageText(chatId, messageId, text, replyMarkup: keyboard).GetAwaiter().GetResult();
        }
    }

    private void Answer(CallbackQuery query, long chatId, string data) //обработка ответа
    {
        if (!_sessions.ContainsKey(chatId))
        {
            _bot.AnswerCallbackQuery(query.Id, "Сначала выберите тест").GetAwaiter().GetResult();
            return;
        }

        var session = _sessions[chatId];
        var parts = data.Split(':');
        var questionId = int.Parse(parts[1]);
        var option = int.Parse(parts[2]);
        var question = session.Questions[session.Index];

        if (question.Id != questionId)
        {
            _bot.AnswerCallbackQuery(query.Id, "Этот вопрос уже пройден").GetAwaiter().GetResult();
            return;
        }

        if (option == question.Correct)
        {
            session.Correct++;
        }

        session.Index++;
        _bot.AnswerCallbackQuery(query.Id).GetAwaiter().GetResult();

        if (session.Index < session.Questions.Count)
        {
            SendQuestion(chatId, session, query.Message!.Id);
        }
        else
        {
            _database.AddResult(session.UserId, session.TestName, session.Correct, session.Questions.Count);
            _sessions.Remove(chatId);
            var percent = session.Correct * 100 / session.Questions.Count;
            var text = "Тест завершён.\nПравильных ответов: " + session.Correct + " из " +
                       session.Questions.Count + " (" + percent + "%)";
            _bot.EditMessageText(chatId, query.Message!.Id, text, replyMarkup: ResultMenu())
                .GetAwaiter().GetResult();
        }
    }

    private void ShowTests(long chatId)
    {
        var tests = _database.GetTests();
        var buttons = new List<InlineKeyboardButton[]>();
        for (var i = 0; i < tests.Count; i++)
        {
            buttons.Add(new[] { InlineKeyboardButton.WithCallbackData(tests[i], "test:" + i) });
        }

        _bot.SendMessage(chatId, "Выберите тест:", replyMarkup: new InlineKeyboardMarkup(buttons))
            .GetAwaiter().GetResult();
    }

    private void ShowHistory(long chatId, long telegramId)
    {
        var history = _database.GetHistory(telegramId);
        var text = history.Count == 0
            ? "Вы ещё не проходили тесты."
            : "Последние результаты:\n" + string.Join("\n", history);

        _bot.SendMessage(chatId, text).GetAwaiter().GetResult();
    }

    private InlineKeyboardMarkup MainMenu()
    {
        return new InlineKeyboardMarkup(new[]
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData("Тесты", "tests"),
                InlineKeyboardButton.WithCallbackData("История", "history")
            }
        });
    }

    private InlineKeyboardMarkup ResultMenu()
    {
        return new InlineKeyboardMarkup(new[]
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData("Список тестов", "tests"),
                InlineKeyboardButton.WithCallbackData("Результаты", "history")
            }
        });
    }
}

public class Session
{
    public int UserId { get; set; }
    public string TestName { get; set; } = "";
    public List<Question> Questions { get; set; } = new();
    public int Index { get; set; }
    public int Correct { get; set; }
}
