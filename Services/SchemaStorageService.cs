using System.Text.Json;
using System.Text.Json.Serialization;
using ArchStudio.Models;

namespace ArchStudio.Services;

public record EntitySchemaDocument(
    int SchemaVersion,
    string? RootNamespace,
    DateTime ExportedAtUtc,
    List<EntityModel> Entities,
    List<EnumModel>? Enums = null);

public class SchemaStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task ExportToFileAsync(string filePath, string? rootNamespace, IEnumerable<EntityModel> entities, IEnumerable<EnumModel>? enums = null)
    {
        var doc = new EntitySchemaDocument(
            SchemaVersion: 2,
            RootNamespace: rootNamespace,
            ExportedAtUtc: DateTime.UtcNow,
            Entities: entities.ToList(),
            Enums: enums?.ToList());

        var json = JsonSerializer.Serialize(doc, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, System.Text.Encoding.UTF8);
    }

    public async Task<EntitySchemaDocument> ImportFromFileAsync(string filePath)
    {
        var json = await File.ReadAllTextAsync(filePath, System.Text.Encoding.UTF8);
        var doc = JsonSerializer.Deserialize<EntitySchemaDocument>(json, JsonOptions);
        if (doc is null || doc.Entities is null)
            throw new InvalidOperationException("Invalid ArchStudio schema JSON format.");

        foreach (var entity in doc.Entities)
        {
            entity.Id = entity.Id == Guid.Empty ? Guid.NewGuid() : entity.Id;
            entity.Properties ??= new List<PropertyModel>();
            foreach (var prop in entity.Properties)
            {
                if (prop.Id == Guid.Empty) prop.Id = Guid.NewGuid();
            }
        }

        return doc;
    }
}
