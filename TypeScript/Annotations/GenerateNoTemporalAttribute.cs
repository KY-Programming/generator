namespace KY.Generator;

/// <summary>
/// Generates <c>DateOnly</c> and <c>TimeOnly</c> as <c>string</c> instead of <c>Temporal.PlainDate</c> and
/// <c>Temporal.PlainTime</c>. Without this attribute the generated code uses the global <c>Temporal</c>, which needs
/// <c>esnext.temporal</c> in the <c>lib</c> of the tsconfig.json and, for browsers that do not ship Temporal yet, a
/// polyfill such as <c>temporal-polyfill/global</c>. ASP.NET reads at most seven fraction digits of a <c>TimeOnly</c>,
/// so a <c>Temporal.PlainTime</c> with nanoseconds has to be rounded before it is sent, e.g. with
/// <c>round({ smallestUnit: "microsecond" })</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Assembly, Inherited = false)]
public class GenerateNoTemporalAttribute : Attribute
{
    public bool NoTemporal { get; }

    /// <param name="noTemporal">Set to false to switch back to Temporal, e.g. for a single class in an assembly that is marked with this attribute</param>
    public GenerateNoTemporalAttribute(bool noTemporal = true)
    {
        this.NoTemporal = noTemporal;
    }
}
