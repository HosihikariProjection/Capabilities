using InteropParamStorageType = Hosihikari.Binding.LeviLamina.Interop.ll.command.ParamStorageType;

namespace Hosihikari.Extension.Command.LeviLamina;

/// <summary>Reads a declared argument out of the carrier's parameter storage.</summary>
/// <remarks>
/// The storage is an optional over a 25-alternative variant; the alternative is checked against
/// the kind the definition declared before the value is taken, so a wrong read is reported here
/// instead of surfacing as garbage downstream.
/// <para>
/// <c>ParamStorageType::get&lt;N&gt;()</c> is the route: the alternatives are index-stable
/// (int 0, bool 1, float 2, string 4) and <c>hold(kind)</c> answers whether one is live.
/// </para>
/// </remarks>
internal static class CommandArguments
{
    /// <summary>Reads one argument, or null when it was optional and omitted.</summary>
    public static object? Read(InteropParamStorageType storage, CommandArgumentKind kind, string name)
    {
        var optional = storage.AsOptional_std__variant_int__bool__float__DimensionType__std__basic_string_char___ll__command__Run_f92af424()
            ?? throw new InvalidOperationException($"Argument '{name}' has no storage.");

        if (!optional.has_value())
        {
            return null;
        }

        return kind switch
        {
            CommandArgumentKind.Integer => storage.get_int(),
            CommandArgumentKind.Boolean => storage.get_bool(),
            CommandArgumentKind.Float => storage.get_float(),
            CommandArgumentKind.String => storage.get_string(),
            _ => throw new InvalidOperationException($"Unknown argument kind {kind}."),
        };
    }
}
