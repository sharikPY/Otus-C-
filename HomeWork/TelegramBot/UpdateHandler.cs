using FastPekar.Core.Entities;
using FastPekar.Core.Services;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace FastPekar.TelegramBot
{
    public class UpdateHandler : IUpdateHandler
    {
        private readonly IUserService _userService;
        private readonly IToDoService _toDoService;
        private readonly IToDoReportService _reportService;

        private static ReplyKeyboardMarkup StartKeyboard => new(new[]
        {
            new[] { new KeyboardButton("/start") }
        })
        { ResizeKeyboard = true };

        private static ReplyKeyboardMarkup MainKeyboard => new(new[]
        {
            new[] { new KeyboardButton("/showtasks"), new KeyboardButton("/showalltasks") },
            new[] { new KeyboardButton("/report") }
        })
        { ResizeKeyboard = true };

        public UpdateHandler(IUserService userService, IToDoService toDoService,
                     IToDoReportService reportService)
        {
            _userService = userService;
            _toDoService = toDoService;
            _reportService = reportService;
        }

        public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct)
        {
            var message = update?.Message;
            if (message == null || string.IsNullOrWhiteSpace(message.Text))
                return;
            if (message.From is null)
                return;

            long telegramUserId = message.From.Id;
            string? telegramUserName = message.From.Username;
            var chat = message.Chat;

            string trimmedInput = message.Text.Trim();
            string command;
            string argument;
            int spaceIndex = trimmedInput.IndexOf(' ');

            if (spaceIndex == -1)
            {
                command = trimmedInput.ToLower();
                argument = string.Empty;
            }
            else
            {
                command = trimmedInput.Substring(0, spaceIndex).ToLower();
                argument = trimmedInput.Substring(spaceIndex + 1).Trim();
            }

            var user = await _userService.GetUserAsync(telegramUserId, ct);

            // Если пользователь не зарегистрирован — доступны только /start /help /info
            if (user == null && command != "/start" && command != "/help" && command != "/info")
            {
                await botClient.SendMessage(chat.Id, "Сначала зарегистрируйтесь командой /start.",
                    replyMarkup: StartKeyboard, cancellationToken: ct);
                return;
            }

            switch (command)
            {
                case "/start":
                    await HandleStart(botClient, chat, telegramUserId, telegramUserName, ct);
                    break;
                case "/help":
                    await HandleHelp(botClient, chat, user, ct);
                    break;
                case "/info":
                    await HandleInfo(botClient, chat, user, ct);
                    break;
                case "/addtask":
                    await HandleAddTask(botClient, chat, user!, argument, ct);
                    break;
                case "/showtasks":
                    await HandleShowTasks(botClient, chat, user!, ct);
                    break;
                case "/showalltasks":
                    await HandleShowAllTasks(botClient, chat, user!, ct);
                    break;
                case "/completetask":
                    await HandleCompleteTask(botClient, chat, argument, ct);
                    break;
                case "/removetask":
                    await HandleRemoveTask(botClient, chat, argument, ct);
                    break;
                case "/report":
                    await HandleReport(botClient, chat, user!, ct);
                    break;
                case "/find":
                    await HandleFind(botClient, chat, user!, argument, ct);
                    break;
                case "/exit":
                    await botClient.SendMessage(chat.Id, user != null
                        ? $"До свидания, {user.TelegramUserName}!"
                        : "До свидания, незнакомец!", cancellationToken: ct);
                    break;
                default:
                    await botClient.SendMessage(chat.Id, "Неизвестная команда. Введите /help для справки.",
                        replyMarkup: user != null ? MainKeyboard : StartKeyboard, cancellationToken: ct);
                    break;
            }
        }

        private async Task HandleStart(ITelegramBotClient botClient, Chat chat,
                                       long telegramUserId, string? telegramUserName, CancellationToken ct)
        {
            var existing = await _userService.GetUserAsync(telegramUserId, ct);
            if (existing != null)
            {
                await botClient.SendMessage(chat.Id,
                    $"Вы уже зарегистрированы, {existing.TelegramUserName}!",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            var user = await _userService.RegisterUserAsync(
                telegramUserId,
                string.IsNullOrWhiteSpace(telegramUserName) ? "Незнакомец" : telegramUserName, ct);

            await botClient.SendMessage(chat.Id,
                $"Приятно познакомиться, {user.TelegramUserName}!\n" +
                $"Ваш UserId: {user.UserId}\n" +
                $"Дата регистрации (UTC): {user.RegisteredAt:yyyy-MM-dd HH:mm:ss}",
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleHelp(ITelegramBotClient botClient, Chat chat, ToDoUser? user, CancellationToken ct)
        {
            string greeting = user != null ? $"{user.TelegramUserName}, " : "";
            var lines = new[]
            {
                $"{greeting}справка по использованию Fast Пекарь:",
                "",
                "  /start        - регистрация",
                "  /help         - справка",
                "  /info         - информация о пекарне",
                "  /addtask <имя> - добавить задачу (пример: /addtask Новая задача)",
                "  /showtasks    - показать активные задачи",
                "  /showalltasks - показать все задачи",
                "  /completetask <Id> - отметить задачу выполненной",
                "  /removetask <Id>   - удалить задачу по Id",
                "  /report       - статистика по задачам",
                "  /find <префикс> - найти задачи по началу имени",
                "  /exit         - выйти"
            };

            var keyboard = user != null ? MainKeyboard : StartKeyboard;
            await botClient.SendMessage(chat.Id, string.Join("\n", lines),
                replyMarkup: keyboard, cancellationToken: ct);
        }

        private async Task HandleInfo(ITelegramBotClient botClient, Chat chat, ToDoUser? user, CancellationToken ct)
        {
            var keyboard = user != null ? MainKeyboard : StartKeyboard;
            await botClient.SendMessage(chat.Id,
                "Приложение: Fast Пекарь\n" +
                "Описание:   Асинхронная система управления доставкой\n" +
                "            выпечки и горячей еды\n" +
                "Версия:     1.0.0\n" +
                "Дата создания: 26.09.2026",
                replyMarkup: keyboard, cancellationToken: ct);
        }

        private async Task HandleAddTask(ITelegramBotClient botClient, Chat chat,
                                         ToDoUser user, string argument, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(argument))
            {
                await botClient.SendMessage(chat.Id,
                    "Укажите имя задачи. Пример: /addtask Новая задача",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            var item = await _toDoService.AddAsync(user, argument, ct);
            await botClient.SendMessage(chat.Id,
                $"Задача добавлена: \"{item.Name}\" (Id: {item.Id})",
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleShowTasks(ITelegramBotClient botClient, Chat chat, ToDoUser user, CancellationToken ct)
        {
            var activeTasks = await _toDoService.GetActiveByUserIdAsync(user.UserId, ct);

            if (activeTasks.Count == 0)
            {
                await botClient.SendMessage(chat.Id, "Список активных задач пуст.",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            var lines = activeTasks.Select((item, i) =>
                $"  {i + 1}. {item.Name} - {item.CreatedAt:dd.MM.yyyy HH:mm:ss} - `{item.Id}`");

            await botClient.SendMessage(chat.Id,
                "Список активных задач:\n" + string.Join("\n", lines),
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleShowAllTasks(ITelegramBotClient botClient, Chat chat, ToDoUser user, CancellationToken ct)
        {
            var allTasks = await _toDoService.GetAllByUserIdAsync(user.UserId, ct);

            if (allTasks.Count == 0)
            {
                await botClient.SendMessage(chat.Id, "Список задач пуст.",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            var lines = allTasks.Select((item, i) =>
                $"  {i + 1}. ({item.State}) {item.Name} - " +
                $"{item.CreatedAt:dd.MM.yyyy HH:mm:ss} - `{item.Id}`");

            await botClient.SendMessage(chat.Id,
                "Список всех задач:\n" + string.Join("\n", lines),
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleCompleteTask(ITelegramBotClient botClient, Chat chat, string argument, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(argument) || !Guid.TryParse(argument.Trim(), out Guid id))
            {
                await botClient.SendMessage(chat.Id,
                    "Укажите корректный Id задачи. " +
                    "Пример: /completetask 73c7940a-ca8c-4327-8a15-9119bffd1d5e",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            await _toDoService.MarkCompletedAsync(id, ct);
            await botClient.SendMessage(chat.Id,
                $"Задача с Id {id} отмечена как выполненная (если была найдена).",
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleRemoveTask(ITelegramBotClient botClient, Chat chat, string argument, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(argument) || !Guid.TryParse(argument.Trim(), out Guid id))
            {
                await botClient.SendMessage(chat.Id,
                    "Укажите корректный Id задачи. " +
                    "Пример: /removetask ffbfe448-4b39-4778-98aa-1aed98f7eed8",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            await _toDoService.DeleteAsync(id, ct);
            await botClient.SendMessage(chat.Id,
                $"Задача с Id {id} удалена (если была найдена).",
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleReport(ITelegramBotClient botClient, Chat chat, ToDoUser user, CancellationToken ct)
        {
            var (total, completed, active, generatedAt) = await _reportService.GetUserStatsAsync(user.UserId, ct);

            await botClient.SendMessage(chat.Id,
                $"Статистика по задачам на {generatedAt:dd.MM.yyyy HH:mm:ss}. " +
                $"Всего: {total}; Завершенных: {completed}; Активных: {active};",
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        private async Task HandleFind(ITelegramBotClient botClient, Chat chat, ToDoUser user, string argument, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(argument))
            {
                await botClient.SendMessage(chat.Id, "Укажите префикс имени. Пример: /find Купить",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            var found = await _toDoService.FindAsync(user, argument, ct);

            if (found.Count == 0)
            {
                await botClient.SendMessage(chat.Id,
                    $"Задачи, начинающиеся на \"{argument}\", не найдены.",
                    replyMarkup: MainKeyboard, cancellationToken: ct);
                return;
            }

            var lines = found.Select((item, i) =>
                $"  {i + 1}. {item.Name} - {item.CreatedAt:dd.MM.yyyy HH:mm:ss} - `{item.Id}`");

            await botClient.SendMessage(chat.Id,
                $"Найденные задачи по префиксу \"{argument}\":\n" + string.Join("\n", lines),
                replyMarkup: MainKeyboard, cancellationToken: ct);
        }

        public Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, HandleErrorSource source, CancellationToken ct)
        {
            Console.WriteLine("=== Ошибка при обработке обновления ===");
            Console.WriteLine($"Source:         {source}");
            Console.WriteLine($"Type:           {exception.GetType().FullName}");
            Console.WriteLine($"Message:        {exception.Message}");
            Console.WriteLine($"StackTrace:     {exception.StackTrace}");
            Console.WriteLine($"InnerException: {exception.InnerException?.Message ?? "нет"}");
            return Task.CompletedTask;
        }
    }
}