using Telegram.Bot.Types.ReplyMarkups;

namespace FastPekar.TelegramBot;

public static class Keyboards
{
    public static ReplyKeyboardMarkup Start => new(new[]
    {
        new[] { new KeyboardButton("/start") }
    })
    { ResizeKeyboard = true };

    public static ReplyKeyboardMarkup Main => new(new[]
    {
        new[] { new KeyboardButton("/addtask") },
        new[] { new KeyboardButton("/showalltasks"), new KeyboardButton("/showtasks") },
        new[] { new KeyboardButton("/report") }
    })
    { ResizeKeyboard = true };

    public static ReplyKeyboardMarkup Cancel => new(new[]
    {
        new[] { new KeyboardButton("/cancel") }
    })
    { ResizeKeyboard = true };
}