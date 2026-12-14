using System.Text.Json;
using FastPekar.Core.DataAccess;
using FastPekar.Core.Entities;

namespace FastPekar.Infrastructure.DataAccess;

public class FileToDoRepository : IToDoRepository
{
    private readonly string _basePath;
    private readonly string _indexPath;
    private Dictionary<Guid, Guid> _index; // itemId -> userId

    public FileToDoRepository(string basePath)
    {
        _basePath = basePath;
        Directory.CreateDirectory(_basePath);
        _indexPath = Path.Combine(_basePath, "index.json");
        _index = LoadOrBuildIndex();
    }

    private Dictionary<Guid, Guid> LoadOrBuildIndex()
    {
        if (File.Exists(_indexPath))
        {
            var json = File.ReadAllText(_indexPath);
            return JsonSerializer.Deserialize<Dictionary<Guid, Guid>>(json) ?? new();
        }

        var idx = new Dictionary<Guid, Guid>();
        foreach (var userDir in Directory.GetDirectories(_basePath))
        {
            if (!Guid.TryParse(Path.GetFileName(userDir), out var userId)) continue;
            foreach (var file in Directory.GetFiles(userDir, "*.json"))
            {
                if (Guid.TryParse(Path.GetFileNameWithoutExtension(file), out var itemId))
                    idx[itemId] = userId;
            }
        }
        File.WriteAllText(_indexPath, JsonSerializer.Serialize(idx));
        return idx;
    }

    private void SaveIndex() =>
        File.WriteAllText(_indexPath, JsonSerializer.Serialize(_index));

    private string GetUserDir(Guid userId) => Path.Combine(_basePath, userId.ToString());
    private string GetItemPath(Guid userId, Guid itemId) =>
        Path.Combine(GetUserDir(userId), $"{itemId}.json");

    private async Task<ToDoItem?> ReadItem(string path, CancellationToken ct)
    {
        if (!File.Exists(path)) return null;
        var json = await File.ReadAllTextAsync(path, ct);
        return JsonSerializer.Deserialize<ToDoItem>(json);
    }

    public async Task<IReadOnlyList<ToDoItem>> GetAllByUserIdAsync(Guid userId, CancellationToken ct)
    {
        var dir = GetUserDir(userId);
        if (!Directory.Exists(dir)) return Array.Empty<ToDoItem>();

        var list = new List<ToDoItem>();
        foreach (var file in Directory.GetFiles(dir, "*.json"))
        {
            var item = await ReadItem(file, ct);
            if (item != null) list.Add(item);
        }
        return list;
    }

    public async Task<IReadOnlyList<ToDoItem>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct)
    {
        var all = await GetAllByUserIdAsync(userId, ct);
        return all.Where(t => t.State == ToDoItemState.Active).ToList();
    }

    public async Task<ToDoItem?> GetAsync(Guid id, CancellationToken ct)
    {
        if (!_index.TryGetValue(id, out var userId)) return null;
        return await ReadItem(GetItemPath(userId, id), ct);
    }

    public async Task AddAsync(ToDoItem item, CancellationToken ct)
    {
        Directory.CreateDirectory(GetUserDir(item.User.UserId));
        var json = JsonSerializer.Serialize(item);
        await File.WriteAllTextAsync(GetItemPath(item.User.UserId, item.Id), json, ct);

        _index[item.Id] = item.User.UserId;
        SaveIndex();
    }

    public async Task UpdateAsync(ToDoItem item, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(item);
        await File.WriteAllTextAsync(GetItemPath(item.User.UserId, item.Id), json, ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        if (_index.TryGetValue(id, out var userId))
        {
            var path = GetItemPath(userId, id);
            if (File.Exists(path)) File.Delete(path);
            _index.Remove(id);
            SaveIndex();
        }
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsByNameAsync(Guid userId, string name, CancellationToken ct)
    {
        var all = await GetAllByUserIdAsync(userId, ct);
        return all.Any(t => t.Name == name);
    }

    public async Task<int> CountActiveAsync(Guid userId, CancellationToken ct)
    {
        var active = await GetActiveByUserIdAsync(userId, ct);
        return active.Count;
    }

    public async Task<IReadOnlyList<ToDoItem>> FindAsync(Guid userId, Func<ToDoItem, bool> predicate, CancellationToken ct)
    {
        var all = await GetAllByUserIdAsync(userId, ct);
        return all.Where(predicate).ToList();
    }
}