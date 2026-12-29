using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>Drives the simulation at its fixed pace and remembers the previous tick, so drawing can blend.</summary>
public sealed class MatchRunner
{
    private const double TickSeconds = 1.0 / Match.TicksPerSecond;

    private readonly List<Command> _waiting = [];
    private readonly Replay _recording;
    private Vector2[] _before, _now;
    private float[] _heading;
    private double _clock;

    public int Speed { get; set; } = 1;

    public MatchRunner(MatchSetup setup, Rules rules)
    {
        Match = new Match(setup, rules);
        _recording = new Replay(setup, rules);
        _before = [];
        _now = [];
        _heading = [];
        ReadPositions();
        ReadPositions();
    }

    public Match Match { get; }
    public Replay Recording => _recording;
    public double TickMilliseconds { get; private set; }

    public void Send(Command command) => _waiting.Add(command);

    /// <summary>Returns how many ticks went by.</summary>
    public int Advance(double seconds)
    {
        _clock = Math.Min(_clock + seconds * Speed, TickSeconds * Look.Now.Match.MostTicksPerFrame);
        int ticks = 0;
        for (; _clock >= TickSeconds; _clock -= TickSeconds, ticks++) Tick();
        return ticks;
    }

    public void Tick()
    {
        long start = Stopwatch.GetTimestamp();
        _recording.Step(Match, _waiting.ToArray());
        TickMilliseconds = Mathf.Lerp(TickMilliseconds, Stopwatch.GetElapsedTime(start).TotalMilliseconds, 0.1);
        _waiting.Clear();
        ReadPositions();
    }

    private void ReadPositions()
    {
        int count = Match.Units.Count;
        (_before, _now) = (_now, _before);
        if (_now.Length != count) Array.Resize(ref _now, count);
        if (_heading.Length != count) Array.Resize(ref _heading, count);
        for (int i = 0; i < count; i++)
        {
            var p = Match.Units.Position(i);
            _now[i] = new Vector2(p.X, p.Z) / Fixed.One;
        }
        // Newcomers have no earlier place: start them where they are.
        int known = _before.Length;
        if (known == count) return;
        Array.Resize(ref _before, count);
        for (int i = known; i < count; i++) _before[i] = _now[i];
    }

    /// <summary>Where to draw a unit between the last two ticks, in metres.</summary>
    public Vector2 PositionOf(int unit, PlanetView planet)
    {
        var step = planet.WrapDelta(_now[unit] - _before[unit]);
        return planet.Wrap(_before[unit] + step * (float)(_clock / TickSeconds));
    }

    public float HeadingOf(int unit, PlanetView planet, float ease)
    {
        var step = planet.WrapDelta(_now[unit] - _before[unit]);
        // Ignore the small shoves inside a standing crowd.
        if (step.Length() > Look.Now.People.SmallestTurnStep) _heading[unit] = Mathf.LerpAngle(_heading[unit], Mathf.Atan2(step.X, step.Y), ease);
        return _heading[unit];
    }
}
