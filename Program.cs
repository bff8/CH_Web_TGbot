using LabHomework;

var config = Config.Read(Path.Combine(AppContext.BaseDirectory, ".env"));
if (config == null)
{
    config = Config.Read(Path.Combine(AppContext.BaseDirectory, "config.txt"));
}

if (config == null)
{
    Console.WriteLine("Не найден .env. Скопируйте .env.example в .env и заполните.");
    return;
}

var token = config.GetValueOrDefault("TELEGRAM_BOT_TOKEN") ?? config.GetValueOrDefault("token");
var db = config.GetValueOrDefault("DATABASE_CONNECTION") ?? config.GetValueOrDefault("db");

if (token == null || db == null)
{
    Console.WriteLine("В .env нет TELEGRAM_BOT_TOKEN или DATABASE_CONNECTION.");
    return;
}

var database = new Database(db);
database.Initialize();

var bot = new Bot(token, database);
bot.Run();
