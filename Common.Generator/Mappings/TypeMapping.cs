using KY.Core;
using KY.Generator.Languages;
using KY.Generator.Templates;
using KY.Generator.Transfer;

namespace KY.Generator.Mappings;

internal class TypeMapping : ITypeMapping
{
    private readonly List<TypeMappingEntry> typeMapping;

    public TypeMapping()
    {
        this.typeMapping = new List<TypeMappingEntry>();
    }

    public TypeMappingEntry Add(Type fromLanguage, string fromType, Type toLanguage, string toType, bool nullable = false, string nameSpace = null, bool fromSystem = false, string constructor = null)
    {
        TypeMappingEntry entry = new(fromLanguage, fromType, toLanguage, toType, nullable, nameSpace, fromSystem, constructor);
        this.typeMapping.Add(entry);
        return entry;
    }

    public TypeMappingEntry Get(ILanguage fromLanguage, string fromType, ILanguage toLanguage)
    {
        TypeMappingEntry mapping = this.TryGet(fromLanguage, fromType, toLanguage);
        if (mapping == null)
        {
            throw new ArgumentException($"Type '{fromType}' for language '{fromLanguage}' not mapped to '{toLanguage}'. Try updating generator or contact generator support team");
        }
        return mapping;
    }

    public TypeMappingEntry? TryGet(ILanguage fromLanguage, string fromType, ILanguage toLanguage)
    {
        // Without a scope a condition can not be evaluated, the unconditional entry of the type applies
        return this.Find(fromLanguage, fromType, toLanguage, entry => entry.Condition == null);
    }

    public TypeMappingEntry? TryGet(ILanguage fromLanguage, string fromType, ILanguage toLanguage, Options options, OptionsBase scope)
    {
        options.AssertIsNotNull(nameof(options));
        scope.AssertIsNotNull(nameof(scope));
        return this.Find(fromLanguage, fromType, toLanguage, entry => entry.Condition == null || entry.Condition(options, scope));
    }

    public TypeMappingEntry TryGet(ILanguage fromLanguage, Type fromType, ILanguage toLanguage)
    {
        if (fromType.IsGenericType)
        {
            string? fullName = fromType.FullName?.Split('`').First();
            string types = string.Join(", ", fromType.GetGenericArguments().Select(x => x.FullName));
            return this.TryGet(fromLanguage, $"{fullName}<{types}>", toLanguage) ?? this.TryGet(fromLanguage, fullName, toLanguage);
        }
        return this.TryGet(fromLanguage, fromType.FullName, toLanguage);
    }

    public void Get(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type)
    {
        if (type == null)
        {
            throw new ArgumentNullException(nameof(type));
        }
        Apply(type, this.TryGet(fromLanguage, GetTypeName(type), toLanguage));
    }

    public void Get(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type, Options options, OptionsBase scope)
    {
        if (type == null)
        {
            throw new ArgumentNullException(nameof(type));
        }
        Apply(type, this.TryGet(fromLanguage, GetTypeName(type), toLanguage, options, scope));
    }

    public ICodeFragment? GetStrictDefault(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type)
    {
        TypeMappingEntry? mapping = this.TryGet(fromLanguage, GetTypeName(type), toLanguage);
        return mapping?.StrictDefault ?? mapping?.Default;
    }

    public ICodeFragment? GetStrictDefault(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type, Options options, OptionsBase scope)
    {
        TypeMappingEntry? mapping = this.TryGet(fromLanguage, GetTypeName(type), toLanguage, options, scope);
        return mapping?.StrictDefault ?? mapping?.Default;
    }

    public ITypeMappingMapSyntax Map<T>()
        where T : ILanguage
    {
        return new TypeMappingSyntax(this, typeof(T));
    }

    private TypeMappingEntry? Find(ILanguage fromLanguage, string fromType, ILanguage toLanguage, Func<TypeMappingEntry, bool> applies)
    {
        fromLanguage.AssertIsNotNull(nameof(fromLanguage));
        fromType.AssertIsNotNull(nameof(fromType));
        toLanguage.AssertIsNotNull(nameof(toLanguage));
        return this.typeMapping.FirstOrDefault(x => (x.FromLanguage == fromLanguage.GetType() || x.FromLanguage == fromLanguage.GetType().BaseType)
                                                    && x.FromType == fromType && (x.ToLanguage == toLanguage.GetType() || x.ToLanguage == toLanguage.GetType().BaseType)
                                                    && applies(x));
    }

    private static string GetTypeName(TypeTransferObject type)
    {
        return string.IsNullOrEmpty(type.Namespace) ? type.Name : string.Join(".", type.Namespace, type.Name);
    }

    private static void Apply(TypeTransferObject type, TypeMappingEntry? mapping)
    {
        if (mapping == null)
        {
            return;
        }
        type.Original = type.Clone();
        type.Name = mapping.ToType;
        type.Namespace = mapping.Namespace;
        type.FromSystem = mapping.FromSystem;
        type.IsNullable = type.IsNullable && mapping.Nullable;
        type.Default = mapping.Default;
    }
}
