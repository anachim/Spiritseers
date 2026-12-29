# Spiritseers: Rise of the Tribes

A real-time strategy game on a small planet without borders. Every tribe is led by a **Spiritseer**, who seeks out the
spirits, receives visions from them, and decides whether to **teach** each one to the tribe or **bind** it to themselves
as a spell.

![The whole planet, seen from afar](docs/images/planet.jpg)

> **This is an early prototype, made for fun.** The graphics are placeholders and there is no opponent yet.

## What works today

- A round world where leaving from the east means coming back from the west, with zoom from the village to the planet
- Ground that can be raised and lowered, and water that flows: rivers, lakes, waterfalls, dams
- A village: people gather, carry, build, farm and have children, on your orders

The Spiritseer, the spirits, combat and multiplayer come next: see the [roadmap](docs/project/roadmap.md).

![A village with a house, a field and two stores](docs/images/village.jpg)

## Playing it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Godot 4.8](https://godotengine.org/download),
the **.NET** version. There is no ready-made download yet.

```
git clone https://github.com/anachim/Spiritseers.git
cd Spiritseers
dotnet build game
```

Then open the `game` folder in Godot and press F5. In the game, **H** shows the controls.

`dotnet test` runs the tests of the simulation.

## Finding your way

- [Wiki](docs/index.md): the rules of the game, how the code works, and what was decided and why
- [CONTRIBUTING](CONTRIBUTING.md): branches, issues, releases and commits
- [Issues](https://github.com/anachim/Spiritseers/issues): what is being worked on

The game takes inspiration from the ideas of *Populous: The Beginning* and *Kainga*. It is not connected to either, and
its code and content are original.

## Licence

[MIT](LICENSE)
