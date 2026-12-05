using KY.Generator.Templates;

namespace KY.Generator.Mappings;

public interface ITypeMappingTypeOrToDetailsSyntax : ITypeMappingTypeSyntax
{
    ITypeMappingTypeOrToDetailsSyntax FromSystem();
    ITypeMappingTypeOrToDetailsSyntax Nullable();
    ITypeMappingTypeOrToDetailsSyntax Namespace(string nameSpace);
    ITypeMappingTypeOrToDetailsSyntax Default(ICodeFragment? code);
    ITypeMappingTypeOrToDetailsSyntax Default(ICodeFragment? notStrictDefaultCode, ICodeFragment? strictDefaultCode);

    /// <summary>
    /// Applies the entry only where the options of the mapped member (or of its class, assembly, ...) fulfil the
    /// condition. Register the unconditional entry for the same type after this one - it is used everywhere else
    /// </summary>
    ITypeMappingTypeOrToDetailsSyntax When<TOptions>(Func<TOptions, bool> condition) where TOptions : OptionsBase<TOptions>;
}
