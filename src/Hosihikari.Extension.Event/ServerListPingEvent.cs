namespace Hosihikari.Extension.Event;

/// <summary>The server is answering a server-list ping.</summary>
/// <remarks>
/// <para>
/// Endstone publishes this from its native <c>ServerListPingEvent</c> when a client pings the
/// server for the server list; LeviLamina and the self-hosted Bedrock carrier do not publish it
/// yet. Endstone dispatches this event asynchronously, so handlers may run on a network thread
/// rather than the server thread.
/// </para>
/// <para>
/// Handlers may rewrite <see cref="Motd"/>, <see cref="NumPlayers"/>,
/// <see cref="MaxPlayers"/>, <see cref="LevelName"/>, <see cref="MinecraftVersionNetwork"/>
/// and <see cref="GameMode"/>; the adapter writes changed values back to the carrier's response.
/// Cancelling suppresses the ping response. The remaining fields are read-only.
/// </para>
/// </remarks>
public sealed class ServerListPingEvent : CancellableExtensionEvent
{
    private string _motd;
    private string _levelName;
    private string _minecraftVersionNetwork;
    private GameMode _gameMode;

    /// <summary>Creates the event for the ping response fields.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="motd"/>, <paramref name="levelName"/>,
    /// <paramref name="minecraftVersionNetwork"/> or <paramref name="serverGuid"/> is
    /// <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="gameMode"/> is not a known game mode.
    /// </exception>
    public ServerListPingEvent(
        string motd,
        int numPlayers,
        int maxPlayers,
        string levelName,
        string minecraftVersionNetwork,
        GameMode gameMode,
        int networkProtocolVersion,
        string serverGuid,
        int localPort,
        int localPortV6
    )
    {
        _motd = motd ?? throw new ArgumentNullException(nameof(motd));
        NumPlayers = numPlayers;
        MaxPlayers = maxPlayers;
        _levelName = levelName ?? throw new ArgumentNullException(nameof(levelName));
        _minecraftVersionNetwork =
            minecraftVersionNetwork
            ?? throw new ArgumentNullException(nameof(minecraftVersionNetwork));
        if (!Enum.IsDefined(gameMode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(gameMode),
                gameMode,
                "Unknown game mode."
            );
        }

        _gameMode = gameMode;
        NetworkProtocolVersion = networkProtocolVersion;
        ServerGuid = serverGuid ?? throw new ArgumentNullException(nameof(serverGuid));
        LocalPort = localPort;
        LocalPortV6 = localPortV6;
    }

    /// <summary>The message of the day shown in the server list.</summary>
    public string Motd
    {
        get => _motd;
        set => _motd = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>The number of players reported in the server list.</summary>
    public int NumPlayers { get; set; }

    /// <summary>The maximum number of players reported in the server list.</summary>
    public int MaxPlayers { get; set; }

    /// <summary>The level name shown in the server list.</summary>
    public string LevelName
    {
        get => _levelName;
        set => _levelName = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>The Minecraft version string reported in the server list.</summary>
    public string MinecraftVersionNetwork
    {
        get => _minecraftVersionNetwork;
        set =>
            _minecraftVersionNetwork = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>The game mode reported in the server list.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The value is not a known game mode.
    /// </exception>
    public GameMode GameMode
    {
        get => _gameMode;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Unknown game mode."
                );
            }

            _gameMode = value;
        }
    }

    /// <summary>The network protocol version.</summary>
    public int NetworkProtocolVersion { get; }

    /// <summary>The unique server GUID.</summary>
    public string ServerGuid { get; }

    /// <summary>The local IPv4 port.</summary>
    public int LocalPort { get; }

    /// <summary>The local IPv6 port.</summary>
    public int LocalPortV6 { get; }
}
