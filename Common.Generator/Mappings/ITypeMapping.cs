using KY.Generator.Languages;
using KY.Generator.Templates;
using KY.Generator.Transfer;

namespace KY.Generator.Mappings;

public interface ITypeMapping
{
    ITypeMappingMapSyntax Map<T>() where T : ILanguage;
    TypeMappingEntry Add(Type fromLanguage, string fromType, Type toLanguage, string toType, bool nullable = false, string? nameSpace = null, bool fromSystem = false, string? constructor = null);
    TypeMappingEntry Get(ILanguage fromLanguage, string fromType, ILanguage toLanguage);
    TypeMappingEntry? TryGet(ILanguage fromLanguage, string fromType, ILanguage toLanguage);
    TypeMappingEntry? TryGet(ILanguage fromLanguage, Type fromType, ILanguage toLanguage);

    /// <summary>
    /// Resolves the mapping for the given scope: entries with a condition (<see cref="TypeMappingEntry.Condition"/>) are
    /// only used if the options of the scope fulfil it
    /// </summary>
    TypeMappingEntry? TryGet(ILanguage fromLanguage, string fromType, ILanguage toLanguage, Options options, OptionsBase scope);

    void Get(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type);

    /// <summary>
    /// Maps the type for the given scope, usually the options of the member, parameter or service the type belongs to.
    /// Entries with a condition (<see cref="TypeMappingEntry.Condition"/>) are only used if these options fulfil it
    /// </summary>
    void Get(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type, Options options, OptionsBase scope);

    ICodeFragment? GetStrictDefault(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type);
    ICodeFragment? GetStrictDefault(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type, Options options, OptionsBase scope);
}
