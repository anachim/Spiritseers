namespace Spiritseers.Simulation;

/// <summary>A match as setup plus commands, with checksums to prove a playback is faithful.</summary>
public sealed class Replay(MatchSetup setup, Rules rules)
{
    public const int ChecksumInterval = Match.TicksPerSecond;
    private const uint Magic = 0x52505353; // "SSPR"
    private const int Version = 7;

    private readonly List<(int Tick, Command Command)> _commands = [];
    private readonly List<ulong> _checksums = [];

    public MatchSetup Setup { get; } = setup;
    public int Ticks { get; private set; }
    public IReadOnlyList<(int Tick, Command Command)> Commands => _commands;

    /// <summary>Advances the simulation and writes down what happened.</summary>
    public void Step(Match simulation, IReadOnlyList<Command> commands)
    {
        if (simulation.Tick != Ticks) throw new InvalidOperationException("The recording must follow the match from its first tick.");
        foreach (var command in commands) _commands.Add((Ticks, command));
        simulation.Step(commands);
        Ticks++;
        if (Ticks % ChecksumInterval == 0) _checksums.Add(simulation.Checksum());
    }

    /// <summary>Plays the match again. Throws at the first checksum that differs.</summary>
    public Match Play(Action<Match>? afterTick = null)
    {
        var simulation = new Match(Setup, rules);
        var now = new List<Command>();
        int next = 0;
        for (int tick = 0; tick < Ticks; tick++)
        {
            now.Clear();
            while (next < _commands.Count && _commands[next].Tick == tick) now.Add(_commands[next++].Command);
            simulation.Step(now);
            if ((tick + 1) % ChecksumInterval == 0 && simulation.Checksum() != _checksums[(tick + 1) / ChecksumInterval - 1])
                throw new InvalidDataException($"The playback differs from the recording by tick {tick + 1}.");
            afterTick?.Invoke(simulation);
        }
        return simulation;
    }

    public void Save(Stream stream)
    {
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Magic);
        writer.Write(Version);
        writer.Write(rules.Fingerprint);
        writer.Write(Setup.Seed);
        writer.Write(Setup.SizeLog2);
        writer.Write(Setup.UnitsPerPlayer);
        writer.Write(Setup.Springs);
        writer.Write(Setup.Villages);
        writer.Write(Ticks);
        writer.Write(_commands.Count);
        foreach (var (tick, command) in _commands)
        {
            writer.Write(tick);
            command.Write(writer);
        }
        foreach (ulong checksum in _checksums) writer.Write(checksum);
    }

    public static Replay Load(Stream stream, Rules rules)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (reader.ReadUInt32() != Magic) throw new InvalidDataException("This is not a Spiritseers replay.");
        if (reader.ReadInt32() is var version and not Version) throw new InvalidDataException($"Replay version {version} is not supported.");
        if (reader.ReadUInt64() != rules.Fingerprint) throw new InvalidDataException("This replay was recorded with different data files.");
        var replay = new Replay(new MatchSetup(reader.ReadUInt64(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean()), rules) { Ticks = reader.ReadInt32() };
        int count = reader.ReadInt32();
        for (int i = 0, last = 0; i < count; i++)
        {
            int tick = reader.ReadInt32();
            if (tick < last || tick >= replay.Ticks) throw new InvalidDataException("Replay commands are out of order.");
            last = tick;
            replay._commands.Add((tick, Command.Read(reader)));
        }
        for (int i = 0; i < replay.Ticks / ChecksumInterval; i++) replay._checksums.Add(reader.ReadUInt64());
        return replay;
    }
}
