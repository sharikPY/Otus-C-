using System.Text.Json;
using FastPekar.Core.DataAccess;
using FastPekar.Core.Entities;

namespace FastPekar.Infrastructure.DataAccess;

public class FileUserRepository : IUserRepository
{
    private readonly string _basePath;

    public FileUserRepository(string basePath)
    {
        _basePath = basePath;
        Directory.CreateDirectory(_basePath);
    }

    private string GetPath(Guid userId) => Path.Combine(_basePath, $"{userId}.json");

    public async Task<ToDoUser?> GetUserAsync(Guid userId, CancellationToken ct)
    {
        var path = GetPath(userId);
        if (!File.Exists(path)) return null;
        var json = await File.ReadAllTextAsync(path, ct);
        return JsonSerializer.Deserialize<ToDoUser>(json);
    }

    public async Task<ToDoUser?> GetUserByTelegramUserIdAsync(long telegramUserId, CancellationToken ct)
    {
        foreach (var file in Directory.GetFiles(_basePath, "*.json"))
        {
            var json = await File.ReadAllTextAsync(file, ct);
            var user = JsonSerializer.Deserialize<ToDoUser>(json);
            if (user?.TelegramUserId == telegramUserId) return user;
        }
        return null;
    }

    public async Task AddAsync(ToDoUser user, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(user);
        await File.WriteAllTextAsync(GetPath(user.UserId), json, ct);
    }
}