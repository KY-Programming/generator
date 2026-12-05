using KY.Generator.Transfer;

namespace KY.Generator.TypeScript;

/// <summary>
/// The C# types that are generated as a Temporal type while <see cref="TypeScriptOptions.Temporal"/> is active. The
/// type mapping and the date conversion of the generated services both read this list, so a type can never be
/// generated as a Temporal type without its received string being converted, or the other way round
/// </summary>
public static class TemporalTypes
{
    public const string PlainDate = "Temporal.PlainDate";
    public const string PlainTime = "Temporal.PlainTime";

    /// <summary>
    /// The full name of the C# type and the Temporal type it is generated as
    /// </summary>
    public static IReadOnlyDictionary<string, string> Types { get; } = new Dictionary<string, string>
    {
        { "System.DateOnly", PlainDate },
        { "System.TimeOnly", PlainTime }
    };

    /// <summary>
    /// Returns the Temporal type the given type is generated as, or <c>null</c>. A type that is already mapped keeps
    /// what its mapping decided, a type that is not mapped yet is decided by the given options - the options of the
    /// member, parameter or service the type belongs to
    /// </summary>
    public static string? Get(TypeTransferObject type, TypeScriptOptions options)
    {
        if (type.Original != null)
        {
            return type.Name is PlainDate or PlainTime ? type.Name : null;
        }
        return options.Temporal && Types.TryGetValue(type.FullName, out string? temporalType) ? temporalType : null;
    }
}
