using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using FastPekar.Core.Entities;
using FastPekar.Core.Services;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace FastPekar.TelegramBot.Scenarios;

public class AddTaskScenario : IScenario
{
    private readonly IUserService _userService;
    private readonly IToDoService _toDoService;

    public AddTaskScenario(IUserService userService, IToDoService toDoService)
    {
        _userService = userService;
        _toDoService = toDoService;
    }

    public bool CanHandle(ScenarioType scenario) => scenario == ScenarioType.AddTask;

    public async Task<ScenarioResult> HandleMessageAsync(
        ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct)
    {
        var message = update.Message!;
        var chatId = message.Chat.Id;

        switch (context.CurrentStep)
        {
            case null:
                {
                    var user = await _userService.GetUserAsync(message.From!.Id, ct);
                    if (user == null)
                    {
                        await bot.SendMessage(chatId, "Сначала зарегистрируйтесь: /start", cancellationToken: ct);
                        return ScenarioResult.Completed;
                    }
                    context.Data["User"] = user;
                    await bot.SendMessage(chatId, "Введите название задачи:", replyMarkup: Keyboards.Cancel, cancellationToken: ct);
                    context.CurrentStep = "Name";
                    return ScenarioResult.Transition;
                }

            case "Name":
                {
                    var user = (ToDoUser)context.Data["User"];
                    var name = message.Text!.Trim();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        await bot.SendMessage(chatId, "Название не может быть пустым. Введите название задачи:", cancellationToken: ct);
                        return ScenarioResult.Transition;
                    }
                    context.Data["Name"] = name;
                    await bot.SendMessage(chatId, "Введите дедлайн в формате dd.MM.yyyy:", cancellationToken: ct);
                    context.CurrentStep = "Deadline";
                    return ScenarioResult.Transition;
                }

            case "Deadline":
                {
                    var text = message.Text!.Trim();
                    if (!DateTime.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var deadline))
                    {
                        await bot.SendMessage(chatId,
                            "Неверный формат. Введите дату в формате dd.MM.yyyy:", cancellationToken: ct);
                        return ScenarioResult.Transition;
                    }

                    var user = (ToDoUser)context.Data["User"];
                    var name = (string)context.Data["Name"];
                    var item = await _toDoService.AddAsync(user, name, deadline, ct);

                    await bot.SendMessage(chatId,
                            $"Задача добавлена: \"{item.Name}\" (Id: {item.Id}), дедлайн: {item.Deadline:dd.MM.yyyy}",
                            replyMarkup: Keyboards.Main, cancellationToken: ct);
                    return ScenarioResult.Completed;
                }

            default:
                return ScenarioResult.Completed;
        }
    }
}