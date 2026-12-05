using KY.Core;
using KY.Generator.Mappings;
using KY.Generator.Templates;
using KY.Generator.Templates.Extensions;
using KY.Generator.Transfer;
using KY.Generator.Transfer.Writers;
using KY.Generator.TypeScript.Extensions;
using KY.Generator.TypeScript.Languages;
using KY.Generator.TypeScript.Templates;

namespace KY.Generator.TypeScript.Transfer;

public class TypeScriptModelWriter : ModelWriter
{
    public TypeScriptModelWriter(Options options, ITypeMapping typeMapping, IEnumerable<ITransferObject> transferObjects, IList<FileTemplate> files)
        : base(options, typeMapping, transferObjects, files)
    { }

    protected override ClassTemplate WriteClass(ModelTransferObject model)
    {
        GeneratorOptions modelOptions = this.Options.Get<GeneratorOptions>(model);
        ClassTemplate classTemplate = base.WriteClass(model);
        if (!model.IsAbstract && !classTemplate.IsInterface && modelOptions.Language.IsTypeScript())
        {
            ConstructorTemplate constructor = classTemplate.AddConstructor();
            constructor.AddParameter(Code.Generic("Partial", classTemplate.ToType()), "init").Optional();
            constructor.WithCode(Code.Static(Code.Type("Object")).Method("assign", Code.This(), Code.Local("init")).Close());
            if (classTemplate.BasedOn.Any(x => !x.ToType().IsInterface))
            {
                // TODO: Add super parameters
                constructor.WithSuper();
            }
        }
        return classTemplate;
    }

    protected override FieldTemplate? AddField(ModelTransferObject model, MemberTransferObject member, ClassTemplate classTemplate)
    {
        if (member.IsOverwrite)
        {
            return null;
        }
        GeneratorOptions fieldOptions = this.Options.Get<GeneratorOptions>(member);
        TypeScriptOptions fieldTypeScriptOptions = this.Options.Get<TypeScriptOptions>(member);
        FieldTemplate fieldTemplate = base.AddField(model, member, classTemplate);
        fieldTemplate.Strict = fieldTypeScriptOptions.Strict;
        fieldTemplate.Type.SetStrict(fieldTypeScriptOptions.Strict);
        if (fieldTemplate.DefaultValue == null && fieldTypeScriptOptions.Strict && !fieldTemplate.IsNullable && !fieldTemplate.IsOptional)
        {
            fieldTemplate.DefaultValue = member.Type?.Default?.Clone();
            if (fieldTemplate.DefaultValue == null && model.Language != null && fieldOptions.Language != null && member.Type != null)
            {
                fieldTemplate.DefaultValue = this.TypeMapping.GetStrictDefault(model.Language, fieldOptions.Language, member.Type.Original ?? member.Type, this.Options, fieldOptions);
            }
        }
        return fieldTemplate;
    }

    protected override PropertyTemplate? AddProperty(ModelTransferObject model, MemberTransferObject member, ClassTemplate classTemplate)
    {
        if (member.IsOverwrite)
        {
            return null;
        }
        TypeScriptOptions propertyOptions = this.Options.Get<TypeScriptOptions>(member);
        PropertyTemplate propertyTemplate = base.AddProperty(model, member, classTemplate);
        propertyTemplate.Strict = propertyOptions.Strict;
        propertyTemplate.Type.SetStrict(propertyOptions.Strict);
        if (propertyTemplate.DefaultValue == null && propertyOptions.Strict && !propertyTemplate.IsNullable)
        {
            propertyTemplate.DefaultValue = member.Type?.Default?.Clone();
        }
        return propertyTemplate;
    }
}
