using System.Text.Json.Serialization;
using LayeredCraft.OptimizedEnums.SystemTextJson;

namespace LayeredCraft.OptimizedEnums.SystemTextJson.Runtime.Fixtures;

// Enums live in their own assembly so a JsonSerializerContext elsewhere must read the attribute from metadata.
[JsonConverter(typeof(OptimizedEnumStringValueJsonConverter<RemoteAlignment>))]
public sealed partial class RemoteAlignment : OptimizedEnum<RemoteAlignment, string>
{
    public static readonly RemoteAlignment Jedi = new("jedi", nameof(Jedi));
    public static readonly RemoteAlignment Sith = new("sith", nameof(Sith));
    private RemoteAlignment(string value, string name) : base(value, name) { }
}

[JsonConverter(typeof(OptimizedEnumInt32ValueJsonConverter<RemoteRank>))]
public sealed partial class RemoteRank : OptimizedEnum<RemoteRank, int>
{
    public static readonly RemoteRank Padawan = new(1, nameof(Padawan));
    public static readonly RemoteRank Knight = new(2, nameof(Knight));
    private RemoteRank(int value, string name) : base(value, name) { }
}
