using KY.Core;
using KY.Generator.Extensions;
using KY.Generator.Languages;
using KY.Generator.Mappings;
using KY.Generator.Models;
using KY.Generator.Templates;
using KY.Generator.Templates.Extensions;
using KY.Generator.Transfer.Extensions;

namespace KY.Generator.Transfer.Writers;

public abstract class TransferWriter : Codeable
{
    protected ITypeMapping TypeMapping { get; }
    protected Options Options { get; }

    protected TransferWriter(Options options, ITypeMapping typeMapping)
    {
        this.TypeMapping = typeMapping;
        this.Options = options;
    }

    protected virtual void AddConstants(ModelTransferObject model, ClassTemplate classTemplate)
    {
        foreach (FieldTransferObject constant in model.Constants)
        {
            GeneratorOptions fieldOptions = this.Options.Get<GeneratorOptions>(constant);
            FieldTemplate fieldTemplate = this.AddField(model, constant, classTemplate).Constant();
            fieldTemplate.DefaultValue = this.ValueToTemplate(constant.Default, model, fieldOptions);
        }
    }

    protected virtual void AddFields(ModelTransferObject model, ClassTemplate classTemplate)
    {
        foreach (FieldTransferObject field in model.Fields)
        {
            GeneratorOptions fieldOptions = this.Options.Get<GeneratorOptions>(field);
            if (fieldOptions.Language?.PrefersProperties == true)
            {
                this.AddProperty(model, field, classTemplate);
            }
            else
            {
                this.AddField(model, field, classTemplate);
            }
        }
    }

    protected virtual void AddProperties(ModelTransferObject model, ClassTemplate classTemplate)
    {
        foreach (PropertyTransferObject property in model.Properties)
        {
            GeneratorOptions propertyOptions = this.Options.Get<GeneratorOptions>(property);
            if (propertyOptions.Language?.PrefersProperties == true)
            {
                this.AddProperty(model, property, classTemplate);
            }
            else
            {
                this.AddField(model, property, classTemplate);
            }
        }
    }

    protected virtual void MapType(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type)
    {
        if (type == null)
        {
            return;
        }
        this.TypeMapping.Get(fromLanguage, toLanguage, type);
        type.Generics.ForEach(x => this.MapType(fromLanguage, toLanguage, x.Type));
    }

    /// <summary>
    /// Maps the type with the options of the given scope - the member, parameter or service the type belongs to.
    /// Mapping entries with a condition (e.g. one that a member can opt out of) are decided by these options
    /// </summary>
    protected virtual void MapType(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type, OptionsBase scope)
    {
        if (type == null)
        {
            return;
        }
        this.TypeMapping.Get(fromLanguage, toLanguage, type, this.Options, scope);
        type.Generics.ForEach(x => this.MapType(fromLanguage, toLanguage, x.Type, scope));
    }

    protected virtual ICodeFragment? DefaultValue(ILanguage fromLanguage, ILanguage toLanguage, TypeTransferObject type)
    {
        return this.TypeMapping.GetStrictDefault(fromLanguage, toLanguage, type);
    }

    protected virtual FieldTemplate? AddField(ModelTransferObject model, MemberTransferObject member, ClassTemplate classTemplate)
    {
        GeneratorOptions fieldOptions = this.Options.Get<GeneratorOptions>(member);
        if (model.Language != null && fieldOptions.Language != null)
        {
            this.MapType(model.Language, fieldOptions.Language, member.Type, fieldOptions);
        }
        this.CheckReferencedType(model, member, member.Type, fieldOptions);
        this.AddUsing(member.Type, classTemplate, fieldOptions);
        FieldTemplate fieldTemplate = classTemplate.AddField(this.FormatFieldName(member, fieldOptions), member.Type.ToTemplate()).Public()
                                                   .WithComment(member.Comment);
        fieldTemplate.IsOptional = member.IsOptional;
        fieldTemplate.IsNullable = member.IsNullable;
        fieldTemplate.DefaultValue = this.ValueToTemplate(member.Default, model, fieldOptions);
        if (fieldOptions.WithOptionalProperties)
        {
            fieldTemplate.Optional();
        }
        return fieldTemplate;
    }

    protected virtual PropertyTemplate? AddProperty(ModelTransferObject model, MemberTransferObject member, ClassTemplate classTemplate)
    {
        bool canRead = true;
        bool canWrite = true;
        if (member is PropertyTransferObject property)
        {
            canRead = property.CanRead;
            canWrite = property.CanWrite;
        }
        GeneratorOptions propertyOptions = this.Options.Get<GeneratorOptions>(member);
        if (model.Language != null && propertyOptions.Language != null)
        {
            this.MapType(model.Language, propertyOptions.Language, member.Type, propertyOptions);
        }
        PropertyTemplate propertyTemplate = classTemplate.AddProperty(this.FormatPropertyName(member, propertyOptions), member.Type.ToTemplate());
        propertyTemplate.HasGetter = canRead;
        propertyTemplate.HasSetter = canWrite;
        propertyTemplate.IsOptional = member.IsOptional;
        propertyTemplate.IsNullable = member.IsNullable;
        propertyTemplate.DefaultValue = this.ValueToTemplate(member.Default, model, propertyOptions);
        if (propertyOptions.WithOptionalProperties)
        {
            propertyTemplate.Optional();
        }
        if (member.Type != model)
        {
            this.CheckReferencedType(model, member, member.Type, propertyOptions);
            this.AddUsing(member.Type, classTemplate, propertyOptions);
        }
        return propertyTemplate;
    }

    protected virtual string FormatFieldName(MemberTransferObject member, GeneratorOptions options)
    {
        return Formatter.FormatField(this.RenameMember(member, options), options);
    }

    protected virtual string FormatPropertyName(MemberTransferObject member, GeneratorOptions options)
    {
        return Formatter.FormatProperty(this.RenameMember(member, options), options);
    }

    /// <summary>
    /// Applies <see cref="GeneratorOptions.Rename"/> and <see cref="GeneratorOptions.ReplaceName"/> to the member
    /// name. The result is formatted by the caller, the casing is not part of the renaming
    /// </summary>
    private string RenameMember(MemberTransferObject member, GeneratorOptions options)
    {
        return options.Rename ?? member.Name.Replace(options.ReplaceName);
    }

    /// <summary>
    /// A member is generated with an import of its type, so the type has to end up somewhere. A type that is
    /// excluded with <see cref="GenerateIgnoreAttribute"/>, or written only through its sub types with
    /// <see cref="GenerateOnlySubTypesAttribute"/>, never gets a file, and the import would point at nothing.
    /// The generation is aborted with the two ways out: drop the member as well, or bind the type to a hand
    /// written file with <see cref="GenerateImportAttribute"/> - the import then points there and the member
    /// keeps working.
    /// </summary>
    protected virtual void CheckReferencedType(ModelTransferObject model, MemberTransferObject member, TypeTransferObject type, GeneratorOptions memberOptions)
    {
        if (type == null || memberOptions.Imports.Any(import => import.Type.Namespace == type.Namespace && import.Type.Name == type.Name))
        {
            return;
        }
        if (type is ModelTransferObject referenced && !referenced.FromSystem && !referenced.IsGenericParameter)
        {
            GeneratorOptions typeOptions = this.Options.Get<GeneratorOptions>(referenced);
            string? attribute = typeOptions.Ignore ? nameof(GenerateIgnoreAttribute)
                                    : typeOptions.OnlySubTypes ? nameof(GenerateOnlySubTypesAttribute)
                                        : null;
            if (attribute != null)
            {
                throw new InvalidOperationException($"{model.Name}.{member.Name} uses {referenced.Name} ({referenced.Namespace}), which is decorated with {attribute} and is therefore not generated. Decorate {model.Name}.{member.Name} with {nameof(GenerateIgnoreAttribute)} to leave the member out, or decorate {model.Name} with {nameof(GenerateImportAttribute)} to import {referenced.Name} from a hand written file");
            }
        }
        type.Generics.Where(x => x.Type != null && x.Alias == null)
            .ForEach(generic => this.CheckReferencedType(model, member, generic.Type, memberOptions));
    }

    protected virtual void AddUsing(TypeTransferObject type, ClassTemplate classTemplate, GeneratorOptions options, string relativeModelPath = "./")
    {
        Import import = options.Imports.FirstOrDefault(import => import.Type.Namespace == type.Namespace && import.Type.Name == type.Name);
        if (import != null)
        {
            classTemplate.AddUsing(null, import.TypeName, import.FileName);
            return;
        }
        if (type is ModelTransferObject model)
        {
            foreach (GenericAliasTransferObject generic in model.Generics.Where(x => x.Type != null))
            {
                this.AddUsing(generic.Type, classTemplate, options, relativeModelPath);
            }
        }
        string importPath = relativeModelPath.Replace("\\", "/").TrimEnd('/');
        if ((!type.FromSystem || type.FromSystem && options.Language.ImportFromSystem)
            && !string.IsNullOrEmpty(type.Namespace)
            && classTemplate.Namespace.Name != type.Namespace
            && !type.IsGenericParameter)
        {
            classTemplate.AddUsing(type, importPath);
        }
        if ((!type.FromSystem || type.FromSystem && options.Language.ImportFromSystem)
            && !string.IsNullOrEmpty(type.FileName)
            && !type.IsGenericParameter)
        {
            classTemplate.AddUsing(type, importPath);
        }
        type.Generics.Where(x => x.Alias == null).ForEach(generic => this.AddUsing(generic.Type, classTemplate, options, relativeModelPath));
    }

    protected virtual ICodeFragment ValueToTemplate<T>(T value, ModelTransferObject model, GeneratorOptions memberOptions)
    {
        if (value == null)
        {
            return null;
        }
        if (value is TypeTransferObject typeTransferObject)
        {
            this.MapType(model.Language, memberOptions.Language, typeTransferObject, memberOptions);
            if (typeTransferObject.Name == "Array")
            {
                return Code.Local("[]");
            }
            return Code.New(typeTransferObject.ToTemplate());
        }
        Type valueType = value.GetType();
        if (valueType.IsEnum)
        {
            TypeTemplate type = Code.Type(Formatter.FormatClass(valueType.Name, memberOptions));
            string property = Formatter.FormatField(value.ToString(), memberOptions);
            return Code.Static(type).Property(property);
        }
        switch (value)
        {
            case int intValue:
                return Code.Number(intValue);
            case long longValue:
                return Code.Number(longValue);
            case short shortValue:
                return Code.Number(shortValue);
            case uint uintValue:
                return Code.Number(uintValue);
            case ulong ulongValue:
                return Code.Number(ulongValue);
            case ushort ushortValue:
                return Code.Number(ushortValue);
            case float floatValue:
                return Code.Number(floatValue);
            case double doubleValue:
                return Code.Number(doubleValue);
            case DateTime dateTimeValue:
                return Code.DateTime(dateTimeValue);
            case bool boolValue:
                return Code.Boolean(boolValue);
            case byte byteValue:
                return Code.Number(byteValue);
            case sbyte sbyteValue:
                return Code.Number(sbyteValue);
            default:
                return Code.String(value?.ToString());
        }
    }
}
