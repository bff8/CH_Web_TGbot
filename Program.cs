using LabHomework;

var config = Config.Read(Path.Combine(AppContext.BaseDirectory, "config.txt"));
if (config == null)
{
    Console.WriteLine("Не найден config.txt. Скопируйте config.example.txt в config.txt и заполните.");
    return;
}

var database = new Database(config["db"]);
database.Initialize();

var bot = new Bot(config["token"], database);
bot.Run();
