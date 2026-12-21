# DCS Dynamic Music Director

Mixes and paces your own music using flight data exported from DCS World, so the music's intensity matches what's happening in your flight.

**Status:** Early development: initial setup.

## How it works

A small script inside DCS exports flight data to the app. The bridge uses predefined rules to work out what is happening (on the ground, takeoff, transit, combat or landing) and passes that to the music engine, which picks music from your own folder at the right intensity to match.

```mermaid
flowchart LR
  subgraph DCS["DCS World"]
    EX["Export.lua + mission hook"]
  end
  subgraph Core["Core app (.NET 10)"]
    B[Bridge] --> M[Music engine]
  end
  EX -- "UDP" --> B
  Lib[("Your music folder")] --> A["Offline analysis"]
  A -- "analysis data" --> M
  M --> Out["Audio device"]
  UI["Desktop UI (planned)"] -.-> Core
```

## Parts

- [Music analysis](analysis/README.md): measures the beats, energy and sound of your music.
- [Music engine](MusicEngine/README.md): plays your music. In progress.

How the music engine chooses what to play: [music engine design](docs/music-engine.md).

## Principles

- Intensity is the main control, so nothing in your folder is excluded outright. You can also provide a separate folder for each airframe, or choose one at the start, to limit and shape the music further.
- Runs locally, with minimal performance impact while DCS is running. An optional AI director may come later.

## Roadmap

- [ ] M0: Project setup, CI and logging
- [ ] M1: Local music analysis
- [ ] M2: Music engine that picks and plays music from the analysis
- [ ] M3: Exporting data from DCS
- [ ] M4: Bridge from the DCS export data to the music engine
- [ ] M5: UI for a more user-friendly experience

## AI disclosure

This project started as a hacked-together proof of concept, built quickly with an AI coding assistant to test whether the idea works and solves the core problems. That proof of concept is kept separately as a reference for a full rebuild.

This repository is the rebuild. I'm writing it myself, step by step, so that I fully understand every part of it. AI will be used in a reviewer capacity, as well as helping with any boilerplate code. The architecture and design choices are my own.

The exception is the music analysis tool (`analysis/`), which is written in Python. I'm mostly a .NET and java developer, so I've had more help from AI there: The design decisions are still my own and all code has been reviewed by a human.

## Licence

MIT. See [LICENSE](LICENSE).
