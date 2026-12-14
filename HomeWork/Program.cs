using System;
using System.Threading;
using System.Threading.Tasks;
using FastPekar.Core.DataAccess;
using FastPekar.Core.Services;
using FastPekar.Infrastructure.DataAccess;
using FastPekar.TelegramBot;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using System.Net;
using System.Net.Http;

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

            IUserRepository userRepo = new InMemoryUserRepository();
            IToDoRepository todoRepo = new InMemoryToDoRepository();

            IUserService userService = new UserService(userRepo);
            IToDoService todoService = new ToDoService(todoRepo, maxTaskCount: 10, maxTaskLength: 100);
            IToDoReportService reportService = new ToDoReportService(todoRepo);

            var handler = new UpdateHandler(userService, todoService, reportService);
            var proxy = new WebProxy("socks5://127.0.0.1:1080");
            var httpHandler = new HttpClientHandler
            {
                Proxy = proxy,
                UseProxy = true
            };
            var httpClient = new HttpClient(httpHandler);

            var botClient = new TelegramBotClient("9269883932:AAEryJVpSU2CD4G-xrwskjie91sFFsj-vmE", httpClient);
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