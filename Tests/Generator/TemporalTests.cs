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
using KY.Generator.Transfer.Writers;
using KY.Generator.TypeScript;
using KY.Generator.TypeScript.Fluent;
using KY.Generator.TypeScript.Languages;
using KY.Generator.TypeScript.Transfer;
using KY.Generator.TypeScript.Writers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KY.Generator.Tests;

/// <summary>
/// DateOnly and TimeOnly are generated as <c>Temporal.PlainDate</c> and <c>Temporal.PlainTime</c> unless
/// <see cref="TypeScriptOptions.Temporal"/> is turned off. Wherever a service receives one of them it converts the
/// string ASP.NET sends into the Temporal type the model declares - the type mapping and the conversion must never
/// disagree
/// </summary>
[TestClass]
public class TemporalTests
{
    private DependencyResolver resolver = null!;
    private List<ITransferObject> transferObjects = null!;
    private List<FileTemplate> files = null!;

    [TestInitialize]
    public void Initialize()
    {
        this.transferObjects = [];
        this.files = [];
        GeneratorEnvironment environment = new();
        environment.LoadedAssemblies.Add(typeof(TemporalTests).Assembly);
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
    public void DateOnlyAndTimeOnlyAreTemporalTypes()
    {
        string output = this.WriteModel<TemporalModel>();

        StringAssert.Contains(output, "public date: Temporal.PlainDate = new Temporal.PlainDate(1, 1, 1);");
        StringAssert.Contains(output, "public time: Temporal.PlainTime = new Temporal.PlainTime();");
        StringAssert.Contains(output, "public optionalDate?: Temporal.PlainDate;");
        StringAssert.Contains(output, "public dates?: Temporal.PlainDate[];");
        Assert.IsFalse(output.Contains("import"), "Temporal is a global namespace, nothing must be imported for it");
    }

    [TestMethod]
    public void OtherDateTypesAreUnchanged()
    {
        string output = this.WriteModel<TemporalModel>();

        StringAssert.Contains(output, "public moment: Date = new Date(0);");
        StringAssert.Contains(output, "public offset: string = \"0001-01-01T00:00:00+00:00\";");
        StringAssert.Contains(output, "public duration: string = \"00:00:00\";");
    }

    [TestMethod]
    public void MemberCanBeGeneratedAsString()
    {
        string output = this.WriteModel<TemporalModel>();

        StringAssert.Contains(output, "public asString: string");
    }

    [TestMethod]
    public void AttributeTurnsTemporalOff()
    {
        string output = this.WriteModel<NoTemporalModel>();

        StringAssert.Contains(output, "public date: string = \"0001-01-01\";");
        StringAssert.Contains(output, "public time: string = \"00:00:00\";");
        Assert.IsFalse(output.Contains("Temporal."));
    }

    [TestMethod]
    public void GlobalOptOutCanBeTurnedBackOnForAType()
    {
        // What a ky-generator.json with "temporal": false does
        Options.GetGlobal<TypeScriptOptions>().Temporal = false;

        string plain = this.WriteModel<PlainDateModel>();
        string reenabled = this.WriteModel<TemporalAgainModel>();

        StringAssert.Contains(plain, "public date: string");
        StringAssert.Contains(reenabled, "public date: Temporal.PlainDate");
    }

    [TestMethod]
    public void FluentTurnsTemporalOff()
    {
        new TypeScriptSyntax(this.resolver.Get<Options>()).NoTemporal();

        string output = this.WriteModel<PlainDateModel>();

        StringAssert.Contains(output, "public date: string");
    }

    [TestMethod]
    public void ReceivedTemporalValuesAreConverted()
    {
        this.ReadController(nameof(TemporalController.GetDate), nameof(TemporalController.GetTime), nameof(TemporalController.GetDates), nameof(TemporalController.GetNullableDate));

        string output = this.WriteService();

        StringAssert.Contains(output, "subject.next(this.fixUndefined(this.convertPlainDate(result)));");
        StringAssert.Contains(output, "subject.next(this.fixUndefined(this.convertPlainTime(result)));");
        StringAssert.Contains(output, "subject.next(this.fixUndefined(result.map(entry => this.convertPlainDate(entry))));");
        StringAssert.Contains(output, "private convertPlainDate(value: string | Temporal.PlainDate): Temporal.PlainDate");
        StringAssert.Contains(output, "private convertPlainDate(value: string | Temporal.PlainDate | undefined): Temporal.PlainDate | undefined {");
        StringAssert.Contains(output, "return typeof(value) === \"string\" ? Temporal.PlainDate.from(value) : value;");
        StringAssert.Contains(output, "return typeof(value) === \"string\" ? Temporal.PlainTime.from(value) : value;");
        Assert.IsFalse(output.Contains("convertDate"), "No DateTime is received");
    }

    [TestMethod]
    public void TemporalValuesOfReceivedModelsAreConverted()
    {
        this.ReadController(nameof(TemporalController.GetModel), nameof(TemporalController.GetModels));

        string output = this.WriteService();

        StringAssert.Contains(output, "this.convertTemporalModelDate(result);");
        StringAssert.Contains(output, "result.forEach(m => this.convertTemporalModelDate(m));");
        StringAssert.Contains(output, "public convertTemporalModelDate(model?: TemporalModel): void {");
        StringAssert.Contains(output, "model.date = this.convertPlainDate(model.date) ?? model.date;");
        StringAssert.Contains(output, "model.time = this.convertPlainTime(model.time) ?? model.time;");
        StringAssert.Contains(output, "model.optionalDate = this.convertPlainDate(model.optionalDate);");
        StringAssert.Contains(output, "model.dates = model.dates?.map(entry => this.convertPlainDate(entry));");
        StringAssert.Contains(output, "model.moment = this.convertDate(model.moment) ?? model.moment;");
        Assert.IsFalse(output.Contains("model.asString ="), "A member generated as string stays a string");
        Assert.IsFalse(output.Contains("model.offset ="));
        Assert.IsFalse(output.Contains("model.duration ="));
    }

    [TestMethod]
    public void ReceivedValuesOfAnOptedOutModelStayStrings()
    {
        this.ReadController(nameof(TemporalController.GetNoTemporalModel));

        string output = this.WriteService();

        Assert.IsFalse(output.Contains("convertPlain"));
        Assert.IsFalse(output.Contains("convertNoTemporalModelDate"));
    }

    [TestMethod]
    public void ActionGeneratedAsStringIsNotConverted()
    {
        this.ReadController(nameof(TemporalController.GetDateAsString));

        string output = this.WriteService();

        StringAssert.Contains(output, "Observable<string>");
        Assert.IsFalse(output.Contains("convertPlainDate"));
    }

    [TestMethod]
    public void SentTemporalValueIsAppendedAsItIs()
    {
        this.ReadController(nameof(TemporalController.Query));

        string output = this.WriteService();

        StringAssert.Contains(output, "date: Temporal.PlainDate");
        StringAssert.Contains(output, "url = this.append(url, date, \"date\");");
        Assert.IsFalse(output.Contains("appendDate"), "toString() of a Temporal type already writes the ISO format ASP.NET reads");
    }

    [TestMethod]
    public void ReceivedDateTimeDeclaresItsConverter()
    {
        this.ReadController(nameof(TemporalController.GetMoment));

        string output = this.WriteService();

        StringAssert.Contains(output, "subject.next(this.fixUndefined(this.convertDate(result)));");
        StringAssert.Contains(output, "private convertDate(value: string | Date | undefined): Date | undefined {");
    }

    [TestMethod]
    public void HubEventsAreConverted()
    {
        this.ReadHub();

        string output = this.WriteService();

        StringAssert.Contains(output, "date = this.convertPlainDate(date);");
        StringAssert.Contains(output, "moment = this.convertDate(moment);");
        StringAssert.Contains(output, "this.convertTemporalModelDate(model);");
        StringAssert.Contains(output, "models?.forEach(m => this.convertTemporalModelDate(m));");
        StringAssert.Contains(output, "dates = dates?.map(entry => this.convertPlainDate(entry));");
        StringAssert.Contains(output, "private convertPlainDate(");
        StringAssert.Contains(output, "private convertDate(");
        StringAssert.Contains(output, "public convertTemporalModelDate(model?: TemporalModel): void {");
        Assert.IsFalse(output.Contains("text = "), "A string is delivered as it is");
    }

    private string WriteModel<T>()
    {
        this.files.Clear();
        this.resolver.Get<ReflectionModelReader>().Read(typeof(T));
        this.resolver.Create<TypeScriptModelWriter>().FormatNames().Write("Output");
        return this.Render(this.files.Single(file => file.Name == Formatter.FormatFile(typeof(T).Name, this.resolver.Get<Options>().Get<GeneratorOptions>(typeof(T)))));
    }

    private void ReadController(params string[] actionNames)
    {
        AspDotNetControllerReader reader = this.resolver.Create<AspDotNetControllerReader>();
        reader.Read(new AspDotNetReadConfiguration { Controller = new AspDotNetReadControllerConfiguration { Namespace = typeof(TemporalController).Namespace, Name = nameof(TemporalController) } });
        HttpServiceTransferObject controller = this.transferObjects.OfType<HttpServiceTransferObject>().Single();
        controller.Actions.RemoveAll(action => !actionNames.Contains(action.Name));
    }

    private void ReadHub()
    {
        AspDotNetHubReader reader = this.resolver.Create<AspDotNetHubReader>();
        reader.Read(new AspDotNetReadConfiguration { Hub = new AspDotNetReadHubConfiguration { Namespace = typeof(TemporalHub).Namespace, Name = nameof(TemporalHub) } });
    }

    private string WriteService()
    {
        AngularServiceWriter writer = this.resolver.Create<AngularServiceWriter>();
        // Configured like the service command does it
        AngularWriteServiceConfiguration service = new();
        service.HttpClient.HasGetOptions = new AngularHttpClientMethodOptions();
        service.HttpClient.HasPostOptions = new AngularHttpClientMethodOptions();
        writer.Write(new AngularWriteConfiguration { Service = service, WriteModels = false });
        return this.Render(this.files.Single(x => x.Name.Contains("service")));
    }

    private string Render(FileTemplate file)
    {
        Output.FileWriter cache = new(file.Options);
        new TypeScriptFileWriter().Write(file, cache);
        return cache.ToString();
    }
}

public class TemporalModel
{
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public DateOnly? OptionalDate { get; set; }
    public List<DateOnly> Dates { get; set; } = [];
    public DateTime Moment { get; set; }
    public DateTimeOffset Offset { get; set; }
    public TimeSpan Duration { get; set; }

    [GenerateProperty(Type = typeof(string))]
    public DateOnly AsString { get; set; }
}

[GenerateNoTemporal]
public class NoTemporalModel
{
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
}

public class PlainDateModel
{
    public DateOnly Date { get; set; }
}

[GenerateNoTemporal(false)]
public class TemporalAgainModel
{
    public DateOnly Date { get; set; }
}

[Route("api/temporal")]
public class TemporalController : ControllerBase
{
    [HttpGet("date")]
    public DateOnly GetDate() => default;

    [HttpGet("time")]
    public TimeOnly GetTime() => default;

    [HttpGet("dates")]
    public List<DateOnly> GetDates() => [];

    [HttpGet("nullable")]
    public DateOnly? GetNullableDate() => null;

    [HttpGet("model")]
    public TemporalModel GetModel() => new();

    [HttpGet("models")]
    public List<TemporalModel> GetModels() => [];

    [HttpGet("no-temporal")]
    public NoTemporalModel GetNoTemporalModel() => new();

    [HttpGet("string")]
    [GenerateMethod(Type = typeof(string))]
    public DateOnly GetDateAsString() => default;

    [HttpGet("query")]
    public void Query(DateOnly date)
    { }

    [HttpGet("moment")]
    public DateTime GetMoment() => default;
}

public interface ITemporalHubClient
{
    Task DateChanged(DateOnly date);
    Task MomentChanged(DateTime moment);
    Task ModelChanged(TemporalModel model);
    Task ModelsChanged(List<TemporalModel> models);
    Task DatesChanged(List<DateOnly> dates);
    Task TextChanged(string text);
}

public class TemporalHub : Hub<ITemporalHubClient>
{
    public Task Send(DateOnly date) => Task.CompletedTask;
}
