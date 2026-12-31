namespace ArchStudio.Models;

public class EnumMemberModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public int? Value { get; set; }
}

public class EnumModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public List<EnumMemberModel> Members { get; set; } = new();
}
