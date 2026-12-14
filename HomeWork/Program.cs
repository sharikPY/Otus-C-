using FastPekar.Core.DataAccess;
using FastPekar.Core.Services;
using FastPekar.Infrastructure.DataAccess;
using FastPekar.TelegramBot;
using FastPekar.TelegramBot.Scenarios;
using System;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using FastPekar.TelegramBot.Scenarios;

namespace FastPekar
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            var dataRoot = Path.Combine(AppContext.BaseDirectory, "data");
            IUserRepository userRepo = new FileUserRepository(Path.Combine(dataRoot, "users"));
            IToDoRepository todoRepo = new FileToDoRepository(Path.Combine(dataRoot, "todos"));

            IUserService userService = new UserService(userRepo);
            IToDoService todoService = new ToDoService(todoRepo, maxTaskCount: 10, maxTaskLength: 100);
            IToDoReportService reportService = new ToDoReportService(todoRepo);

            var scenarios = new IScenario[]
            {
                new AddTaskScenario(userService, todoService)
            };
            var contextRepo = new InMemoryScenarioContextRepository();

            var handler = new UpdateHandler(userService, todoService, reportService, scenarios, contextRepo);

            // Вставьте сюда токен от @BotFather
            const string botToken = "YOUR_BOT_TOKEN_HERE";

            if (botToken == "YOUR_BOT_TOKEN_HERE")
            {
                Console.WriteLine("Укажите токен бота (переменная botToken в Program.cs).");
                return;
            }

            var botClient = new TelegramBotClient(botToken);

            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = [UpdateType.Message],
                DropPendingUpdates = true
            };

            botClient.StartReceiving(handler, receiverOptions, cts.Token);

            await botClient.SetMyCommands(new[]
            {
                new BotCommand { Command = "start",        Description = "Регистрация" },
                new BotCommand { Command = "help",         Description = "Справка" },
                new BotCommand { Command = "info",         Description = "Информация о боте" },
                new BotCommand { Command = "addtask",      Description = "Добавить задачу" },
                new BotCommand { Command = "showtasks",    Description = "Активные задачи" },
                new BotCommand { Command = "showalltasks", Description = "Все задачи" },
                new BotCommand { Command = "completetask", Description = "Завершить задачу" },
                new BotCommand { Command = "removetask",   Description = "Удалить задачу" },
                new BotCommand { Command = "report",       Description = "Статистика" },
                new BotCommand { Command = "find",         Description = "Поиск по префиксу" },
                new BotCommand { Command = "exit",         Description = "Выход" },
            }, cancellationToken: cts.Token);

            var me = await botClient.GetMe(cts.Token);
            Console.WriteLine($"{me.FirstName} запущен!");
            Console.WriteLine("Нажмите клавишу A для выхода");

            while (!cts.IsCancellationRequested)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true);
                    if (key.Key == ConsoleKey.A)
                    {
                        cts.Cancel();
                        break;
                    }
                    Console.WriteLine($"Бот: {me.FirstName}, @{me.Username}, Id: {me.Id}");
                }
                await Task.Delay(100);
            }
        }
    }
}