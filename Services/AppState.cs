using ArchStudio.Models;

namespace ArchStudio.Services;

public class AppState
{
    public string? WorkspacePath { get; private set; }
    public string? RootNamespace { get; private set; }
    public bool HasWebUIProject { get; private set; } = true;
    public bool HasTestsFolder { get; private set; } = true;
    public List<EntityModel> Entities { get; } = new();
    public List<EnumModel> Enums { get; } = new();
    public EntityModel? ActiveEntity { get; private set; }

    public event Action? OnStateChanged;

    public void SetWorkspace(string path, string rootNamespace)
    {
        WorkspacePath = path;
        RootNamespace = rootNamespace;
        var webUiDir = Path.Combine(path, "src", "Presentation", $"{rootNamespace}.WebUI");
        HasWebUIProject = Directory.Exists(webUiDir);
        HasTestsFolder = Directory.Exists(Path.Combine(path, "tests"));
        NotifyStateChanged();
    }

    public void AddEntity()
    {
        var entity = new EntityModel();
        Entities.Add(entity);
        ActiveEntity = entity;
        NotifyStateChanged();
    }

    public void LoadExistingEntities(IEnumerable<EntityModel> existingEntities)
    {
        Entities.Clear();
        Entities.AddRange(existingEntities);
        ActiveEntity = Entities.FirstOrDefault();
        NotifyStateChanged();
    }

    public void SetActiveEntity(EntityModel entity)
    {
        ActiveEntity = entity;
        NotifyStateChanged();
    }

    public void RemoveEntity(EntityModel entity)
    {
        Entities.Remove(entity);
        if (ActiveEntity == entity)
            ActiveEntity = Entities.FirstOrDefault();
        NotifyStateChanged();
    }

    public EnumModel AddEnum(string? name = null)
    {
        var model = new EnumModel
        {
            Name = string.IsNullOrWhiteSpace(name) ? $"Status{Enums.Count + 1}" : name.Trim(),
            Members = new List<EnumMemberModel>
            {
                new() { Name = "Draft", Value = 0 },
                new() { Name = "Active", Value = 1 },
                new() { Name = "Archived", Value = 2 }
            }
        };
        Enums.Add(model);
        NotifyStateChanged();
        return model;
    }

    public void RemoveEnum(EnumModel enumModel)
    {
        Enums.Remove(enumModel);
        NotifyStateChanged();
    }

    public void NotifyStateChanged() => OnStateChanged?.Invoke();
}
