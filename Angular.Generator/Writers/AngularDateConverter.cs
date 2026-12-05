using KY.Core;
using KY.Generator.Extensions;
using KY.Generator.Templates;
using KY.Generator.Templates.Extensions;
using KY.Generator.Transfer;
using KY.Generator.TypeScript;
using KY.Generator.TypeScript.Templates.Extensions;

namespace KY.Generator.Angular.Writers;

/// <summary>
/// Writes the code of a generated service that turns the strings of a received response into the types the models
/// declare: <c>Date</c> for DateTime and, while <see cref="TypeScriptOptions.Temporal"/> is active, the Temporal type of
/// <see cref="TemporalTypes"/>. Sent values need no code - JSON.stringify and toString() of all of them already write
/// the format ASP.NET reads. One instance belongs to one generated service class
/// </summary>
public class AngularDateConverter : Codeable
{
    private const string convertDateName = "convertDate";
    private const string convertPlainDateName = "convertPlainDate";
    private const string convertPlainTimeName = "convertPlainTime";
    private readonly Options options;
    private readonly IEnumerable<ITransferObject> transferObjects;
    private readonly ClassTemplate classTemplate;
    private readonly Func<ModelTransferObject, TypeTemplate> getModelType;
    private readonly Action<ModelTransferObject> addUsing;
    private readonly List<MethodTemplate> modelMethods = [];
    private readonly HashSet<string> usedValueConverters = [];

    /// <param name="options">The options of the current command</param>
    /// <param name="transferObjects">All read transfer objects, to resolve the models of list entries</param>
    /// <param name="classTemplate">The service the conversion is written to</param>
    /// <param name="getModelType">The type a model arrives as - differs from the model itself where it is generated with signals, the dates are converted before the values are wrapped</param>
    /// <param name="addUsing">Imports the given model into the service</param>
    public AngularDateConverter(Options options, IEnumerable<ITransferObject> transferObjects, ClassTemplate classTemplate, Func<ModelTransferObject, TypeTemplate> getModelType, Action<ModelTransferObject> addUsing)
    {
        this.options = options;
        this.transferObjects = transferObjects;
        this.classTemplate = classTemplate;
        this.getModelType = getModelType;
        this.addUsing = addUsing;
    }

    /// <summary>
    /// Returns the name of the method that converts a single received value of the given type, or <c>null</c> if the
    /// value is used as it arrives
    /// </summary>
    /// <param name="type">The type of the value, nullable or not</param>
    /// <param name="typeScriptOptions">The options of the member, parameter or service the value belongs to</param>
    public string? GetValueConverter(TypeTransferObject? type, TypeScriptOptions typeScriptOptions)
    {
        if (type == null)
        {
            return null;
        }
        TypeTransferObject valueType = type.IgnoreNullable();
        return TemporalTypes.Get(valueType, typeScriptOptions) switch
        {
            TemporalTypes.PlainDate => convertPlainDateName,
            TemporalTypes.PlainTime => convertPlainTimeName,
            _ => valueType.OriginalName == nameof(DateTime) ? convertDateName : null
        };
    }

    /// <summary>
    /// Returns the expression that converts the given received value, e.g. <c>this.convertDate(value)</c>, or <c>null</c>
    /// if the value is used as it arrives
    /// </summary>
    public ICodeFragment? ConvertValue(ICodeFragment value, TypeTransferObject? type, TypeScriptOptions typeScriptOptions)
    {
        string? converter = this.Use(this.GetValueConverter(type, typeScriptOptions));
        return converter == null ? null : Code.This().Method(converter, value);
    }

    /// <summary>
    /// Returns the expression that converts every entry of the given received list, e.g.
    /// <c>list.map(entry => this.convertDate(entry))</c>, or <c>null</c> if the entries are used as they arrive
    /// </summary>
    public ICodeFragment? ConvertEntries(ChainedCodeFragment list, TypeTransferObject? entryType, TypeScriptOptions typeScriptOptions)
    {
        string? converter = this.Use(this.GetValueConverter(entryType, typeScriptOptions));
        return converter == null ? null : list.Method("map", Code.Lambda("entry", Code.This().Method(converter, Code.Local("entry"))));
    }

    /// <summary>
    /// Returns the statement that converts the received value of the given local variable (or parameter) in place, or
    /// <c>null</c> if it is used as it arrives. Covers a single value, a list of values, a model and a list of models
    /// </summary>
    public ICodeFragment? ConvertInPlace(string name, TypeTransferObject type, TypeScriptOptions typeScriptOptions)
    {
        if (this.ConvertValue(Code.Local(name), type, typeScriptOptions) is { } convertedValue)
        {
            return Code.Local(name).Assign(convertedValue).Close();
        }
        ModelTransferObject? model = this.ResolveModel(type.IgnoreNullable());
        if (model != null && model.IsEnumerable())
        {
            TypeTransferObject? entryType = model.Generics.FirstOrDefault()?.Type;
            if (this.ConvertEntries(Code.Local(name + "?"), entryType, typeScriptOptions) is { } convertedEntries)
            {
                return Code.Local(name).Assign(convertedEntries).Close();
            }
            if (this.WriteModel(this.ResolveModel(entryType)) is { } entryMethod)
            {
                return Code.Local(name + "?").Method("forEach", Code.Lambda("m", Code.This().Method(entryMethod, Code.Local("m")))).Close();
            }
            return null;
        }
        return this.WriteModel(model) is { } method ? Code.This().Method(method, Code.Local(name)).Close() : null;
    }

    /// <summary>
    /// Writes a public <c>convertMyModelDate</c> method that converts all dates of the given model and of the models
    /// it contains in place. Returns the name of the method, or <c>null</c> if the model contains no dates
    /// </summary>
    public string? WriteModel(ModelTransferObject? model)
    {
        if (model == null)
        {
            return null;
        }
        string methodName = $"convert{model.Name.ToPascalCase()}Date";
        if (this.modelMethods.Any(x => x.Name.Equals(methodName, StringComparison.InvariantCultureIgnoreCase)))
        {
            return methodName;
        }
        this.addUsing(model);
        bool hasDate = false;
        MethodTemplate method = this.classTemplate.AddMethod(methodName, Code.Void())
                                    .WithParameter(this.getModelType(model), "model?")
                                    .WithCode(Code.If(Code.Local("!model")).WithCode(Code.Return()));
        // Registered before the members are walked, otherwise a self referencing model ends in an endless loop
        this.modelMethods.Add(method);
        foreach (PropertyTransferObject property in model.Properties)
        {
            TypeTransferObject type = model.Generics.FirstOrDefault(generic => generic.Alias?.Name == property.Name)?.Type ?? property.Type;
            GeneratorOptions propertyOptions = this.options.Get<GeneratorOptions>(property);
            TypeScriptOptions propertyTypeScriptOptions = this.options.Get<TypeScriptOptions>(property);
            string propertyName = Formatter.FormatProperty(property.Name, propertyOptions);
            bool isOptional = property.IsOptional || property.Type.IsNullable;
            if (this.ConvertValue(Code.Local("model").Field(propertyName), type, propertyTypeScriptOptions) is { } convertedValue)
            {
                hasDate = true;
                AssignTemplate assignTemplate = Code.Local("model").Field(propertyName).Assign(convertedValue);
                method.WithCode(isOptional ? assignTemplate.Close() : assignTemplate.NullCoalescing(Code.Local("model").Field(propertyName).Close()));
                continue;
            }
            ModelTransferObject? propertyModel = type as ModelTransferObject;
            TypeTransferObject? entryType = propertyModel?.Generics.FirstOrDefault()?.Type;
            entryType = entryType == null ? null : model.Generics.FirstOrDefault(generic => generic.Alias?.Name == entryType.Name)?.Type ?? entryType;
            ModelTransferObject? entryModel = this.ResolveModel(entryType);
            if (propertyModel != null && propertyModel.IsEnumerable() && entryModel != null)
            {
                string listName = isOptional ? propertyName + "?" : propertyName;
                if (this.ConvertEntries(Code.Local("model").Field(listName), entryModel, propertyTypeScriptOptions) is { } convertedEntries)
                {
                    hasDate = true;
                    method.WithCode(Code.Local("model").Field(propertyName).Assign(convertedEntries).Close());
                }
                else if (this.WriteModel(entryModel) is { } entryMethod)
                {
                    hasDate = true;
                    method.WithCode(Code.Local("model").Field(propertyName + "?").Method("forEach", Code.Lambda("m", Code.This().Method(entryMethod, Code.Local("m")))).Close());
                }
            }
            else if (propertyModel != null && propertyModel.Properties.Count > 0 && this.WriteModel(propertyModel) is { } propertyMethod)
            {
                hasDate = true;
                method.WithCode(Code.This().Method(propertyMethod, Code.Local("model").Field(propertyName)).Close());
            }
        }
        if (hasDate)
        {
            return methodName;
        }
        this.modelMethods.Remove(method);
        this.classTemplate.Methods.Remove(method);
        return null;
    }

    /// <summary>
    /// Writes the private methods that convert a single value - only those the written conversion uses
    /// </summary>
    public void WriteValueConverters()
    {
        if (this.usedValueConverters.Contains(convertDateName))
        {
            this.classTemplate.AddMethod(convertDateName, Code.UnionType(Code.Type("Date"), Code.Undefined())).Private()
                .WithParameter(Code.UnionType(Code.Type("string"), Code.Type("Date"), Code.Undefined()), "value")
                .AddOverload(overload => overload
                                         .WithParameter(Code.UnionType(Code.Type("string"), Code.Type("Date")), "value")
                                         .WithReturnType(Code.Type("Date"))
                )
                .WithCode(Code.Return(Code.InlineIf(Code.Local("value").Equals().String("0001-01-01T00:00:00"),
                    Code.New(Code.Type("Date"), Code.String("0001-01-01T00:00:00Z")),
                    Code.InlineIf(Code.TypeScript("typeof(value) === \"string\""),
                        Code.New(Code.Type("Date"), Code.Local("value")),
                        Code.Local("value")
                    )
                )));
        }
        if (this.usedValueConverters.Contains(convertPlainDateName))
        {
            this.AddTemporalConverter(convertPlainDateName, TemporalTypes.PlainDate);
        }
        if (this.usedValueConverters.Contains(convertPlainTimeName))
        {
            this.AddTemporalConverter(convertPlainTimeName, TemporalTypes.PlainTime);
        }
    }

    /// <summary>
    /// Moves the <c>convertMyModelDate</c> methods behind all other methods of the service
    /// </summary>
    public void MoveModelMethodsToEnd()
    {
        this.classTemplate.Methods.RemoveRange(this.modelMethods);
        this.classTemplate.Methods.AddRange(this.modelMethods);
    }

    /// <summary>
    /// <c>from</c> reads the ISO 8601 string ASP.NET writes for DateOnly/TimeOnly. A value that is no string anymore was
    /// converted before and is passed through
    /// </summary>
    private void AddTemporalConverter(string name, string temporalType)
    {
        this.classTemplate.AddMethod(name, Code.UnionType(Code.Type(temporalType), Code.Undefined())).Private()
            .WithParameter(Code.UnionType(Code.Type("string"), Code.Type(temporalType), Code.Undefined()), "value")
            .AddOverload(overload => overload
                                     .WithParameter(Code.UnionType(Code.Type("string"), Code.Type(temporalType)), "value")
                                     .WithReturnType(Code.Type(temporalType))
            )
            .WithCode(Code.Return(Code.InlineIf(Code.TypeScript("typeof(value) === \"string\""),
                Code.Static(Code.Type(temporalType)).Method("from", Code.Local("value")),
                Code.Local("value")
            )));
    }

    private string? Use(string? converter)
    {
        if (converter != null)
        {
            this.usedValueConverters.Add(converter);
        }
        return converter;
    }

    private ModelTransferObject? ResolveModel(TypeTransferObject? type)
    {
        if (type == null)
        {
            return null;
        }
        return type as ModelTransferObject ?? this.transferObjects.OfType<ModelTransferObject>().FirstOrDefault(x => x.Name == type.Name && x.Namespace == type.Namespace);
    }
}
