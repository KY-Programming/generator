using KY.Core.Dependency;
using KY.Generator.Angular;
using KY.Generator.Angular.Configurations;
using KY.Generator.Angular.Writers;
using KY.Generator.AspDotNet;
using KY.Generator.AspDotNet.Configurations;
using KY.Generator.AspDotNet.Readers;
using KY.Generator.Mappings;
using KY.Generator.Models;
using KY.Generator.Reflection.Extensions;
using KY.Generator.Reflection.Readers;
using KY.Generator.Templates;
using KY.Generator.Transfer;
using KY.Generator.TypeScript;
using KY.Generator.TypeScript.Languages;
using KY.Generator.TypeScript.Writers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KY.Generator.Tests;

/// <summary>
/// ASP.NET writes a returned string as it is, every other result as JSON. The service reads a response as text only
/// where both sides are a string: a string declared via <see cref="GenerateMethodAttribute"/> over another type still
/// arrives as JSON - read as text a DateOnly would keep its quotes - and a text declared as another type is parsed
/// </summary>
[TestClass]
public class TextResponseTests
{
    private const string readAsText = "httpOptions = { responseType: 'text', ...this.httpOptions, ...httpOptions};";
    private const string readAsJson = "httpOptions = { ...this.httpOptions, ...httpOptions};";
    private DependencyResolver resolver = null!;
    private List<ITransferObject> transferObjects = null!;
    private List<FileTemplate> files = null!;

    [TestInitialize]
    public void Initialize()
    {
        this.transferObjects = [];
        this.files = [];
        GeneratorEnvironment environment = new();
        environment.LoadedAssemblies.Add(typeof(TextResponseTests).Assembly);
        this.resolver = new DependencyResolver();
        this.resolver.Bind<Options>().ToSingleton();
        this.resolver.Bind<IEnvironment>().To(environment);
        this.resolver.Bind<ITypeMapping>().ToSingleton<TypeMapping>();
        this.resolver.Bind<List<ITransferObject>>().To(this.transferObjects);
        this.resolver.Bind<List<FileTemplate>>().To(this.files);
        this.resolver.Bind<GeneratorTypeLoader>().ToSingleton();
        this.resolver.Bind<ReflectionModelReader>().ToSingleton();
        this.resolver.Bind<IOptionsFactory>().ToSingleton<GeneratorOptionsFactory>();
        this.resolver.Bind<IOptionsFactory>().ToSingleton<TypeScriptOptionsFactory>();
        this.resolver.Bind<IOptionsFactory>().ToSingleton<AngularOptionsFactory>();
        this.resolver.Bind<IOptionsFactory>().ToSingleton<AspDotNetOptionsFactory>();
        this.resolver.Get<ITypeMapping>().Initialize();
        Options.Register(() => this.resolver.Get<List<IOptionsFactory>>());
        Options.ClearGlobal();
        Options.GetGlobal<GeneratorOptions>().Language = new TypeScriptLanguage(this.resolver);
    }

    [TestCleanup]
    public void Cleanup()
    {
        Options.ClearGlobal();
    }

    [TestMethod]
    [DataRow(nameof(TextController.GetText))]
    [DataRow(nameof(TextController.GetTextAsync))]
    [DataRow(nameof(TextController.GetTextResult))]
    public void StringIsReadAsText(string actionName)
    {
        HttpServiceActionTransferObject action = this.Read(actionName);

        string output = this.Write();

        Assert.IsTrue(action.ReturnsText);
        StringAssert.Contains(output, "): Observable<string> {");
        StringAssert.Contains(output, readAsText);
    }

    [TestMethod]
    [DataRow(nameof(TextController.GetDateAsString))]
    [DataRow(nameof(TextController.GetGuidAsString))]
    public void StringDeclaredOverJsonIsReadAsJson(string actionName)
    {
        HttpServiceActionTransferObject action = this.Read(actionName);

        string output = this.Write();

        Assert.IsFalse(action.ReturnsText, "The backend still serializes its own type");
        StringAssert.Contains(output, "): Observable<string> {");
        StringAssert.Contains(output, readAsJson);
        Assert.IsFalse(output.Contains("responseType: 'text'"));
    }

    [TestMethod]
    public void TextDeclaredAsModelIsParsedAsJson()
    {
        HttpServiceActionTransferObject action = this.Read(nameof(TextController.GetModelFromText));

        string output = this.Write();

        Assert.IsTrue(action.ReturnsText);
        StringAssert.Contains(output, "): Observable<TextModel> {");
        StringAssert.Contains(output, readAsJson);
        Assert.IsFalse(output.Contains("responseType: 'text'"));
    }

    private HttpServiceActionTransferObject Read(string actionName)
    {
        AspDotNetControllerReader reader = this.resolver.Create<AspDotNetControllerReader>();
        reader.Read(new AspDotNetReadConfiguration { Controller = new AspDotNetReadControllerConfiguration { Namespace = typeof(TextController).Namespace, Name = nameof(TextController) } });
        HttpServiceTransferObject controller = this.transferObjects.OfType<HttpServiceTransferObject>().Single();
        controller.Actions.RemoveAll(action => action.Name != actionName);
        return controller.Actions.Single();
    }

    private string Write()
    {
        AngularServiceWriter writer = this.resolver.Create<AngularServiceWriter>();
        // Configured like the service command does it
        AngularWriteServiceConfiguration service = new();
        service.HttpClient.HasGetOptions = new AngularHttpClientMethodOptions();
        service.HttpClient.HasPostOptions = new AngularHttpClientMethodOptions();
        writer.Write(new AngularWriteConfiguration { Service = service, WriteModels = false });
        FileTemplate file = this.files.Single(x => x.Name.Contains("service"));
        Output.FileWriter cache = new(file.Options);
        new TypeScriptFileWriter().Write(file, cache);
        return cache.ToString();
    }
}

public class TextModel
{
    public string Name { get; set; } = "";
}

[Route("api/text")]
public class TextController : ControllerBase
{
    [HttpGet("text")]
    public string GetText() => "";

    [HttpGet("async")]
    public async Task<string> GetTextAsync() => await Task.FromResult("");

    [HttpGet("result")]
    public ActionResult<string> GetTextResult() => "";

    [HttpGet("date")]
    [GenerateMethod(Type = typeof(string))]
    public DateOnly GetDateAsString() => default;

    [HttpGet("guid")]
    [GenerateMethod(TypeName = "string")]
    public Guid GetGuidAsString() => default;

    [HttpGet("model")]
    [GenerateMethod(Type = typeof(TextModel))]
    public string GetModelFromText() => "{}";
}
