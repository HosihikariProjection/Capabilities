using Hosihikari.Binding.Bedrock.Interop;
using Hosihikari.Carrier;
using Hosihikari.Extension.Abstractions;
using Microsoft.Extensions.Logging;
using InteropActor = Hosihikari.Binding.Bedrock.Interop.Actor;
using InteropEntityContext = Hosihikari.Binding.Bedrock.Interop.EntityContext;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;

namespace Hosihikari.Extension.Command.Bedrock;

/// <summary>Installs the command capability on the self-hosted Bedrock carrier.</summary>
/// <remarks>
/// Self-registers the service, so <see cref="CommandExtension.IsAvailable"/> answers true even
/// before the server reaches its command setup: registrations queue and flush from the shim's
/// capture callback. No host handle is involved. The shim sits beside this assembly in the
/// carrier package, the same place the payload check already requires it.
/// <para>
/// A missing shim or a failed hook install logs and leaves the capability unregistered; startup
/// never aborts on it.
/// </para>
/// </remarks>
public sealed class CommandServiceComponent : ICarrierComponent
{
    /// <summary>The shim file name, next to the carrier package.</summary>
    public const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private BedrockCommandService? _service;
    private NativeDirector? _director;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_service is not null)
        {
            throw new InvalidOperationException("The command service is already started.");
        }

        try
        {
            var directory = System.IO.Path.GetDirectoryName(
                typeof(CommandServiceComponent).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            var shimPath = System.IO.Path.Combine(directory, ShimFileName);
            if (!File.Exists(shimPath))
            {
                throw new FileNotFoundException("The Bedrock binding shim is missing.", shimPath);
            }

            var director = new NativeDirector(shimPath);
            var service = new BedrockCommandService(
                director,
                ResolvePlayer,
                message => context.Logger.LogWarning("{Message}", message)
            );
            service.Attach();
            _director = director;
            _service = service;
            CommandExtension.Use(service);
            context.Logger.LogInformation("The command adapter is ready.");
        }
        catch (Exception exception)
        {
            context.Logger.LogError(exception, "The command adapter could not be installed.");
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _service?.Stop();
        _service = null;
        _director?.Release();
        _director = null;
        return ValueTask.CompletedTask;
    }

    /// <summary>Resolves an origin entity to a player view when it is one.</summary>
    private static IPlayerView? ResolvePlayer(nint actorHandle)
    {
        var actor = InteropActor.Borrow(actorHandle);
        if (!actor.isPlayer())
        {
            return null;
        }

#if BEDROCK_ENTITY_CONTEXT_SUFFIXED
        var context = actor.getEntityContext_c5680340();
        if (context is null)
        {
            return null;
        }
#else
        // The frozen 1.21.3 surface marks this member unprojected and the wrapper throws.
        var context = InteropEntityContext.Borrow(actor.getEntityContext());
#endif

        var player = InteropPlayer.tryGetFromEntity(context, false);
        return player is null ? null : new BedrockPlayerView(player, actor.getNameTag());
    }
}
