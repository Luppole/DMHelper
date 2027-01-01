# DM Helper

A Windows desktop app that helps Dungeon Masters prepare and run fifth edition games. It works offline and needs no account.

[![Build](https://github.com/Luppole/DMHelper/actions/workflows/build.yml/badge.svg)](https://github.com/Luppole/DMHelper/actions/workflows/build.yml)

![The combat tracker, with initiative order, hit points and the current turn highlighted](docs/screenshots/combat.png)

## Features

- **Campaigns**: keep session notes, NPCs, locations and players for each campaign, and send the whole party to the combat tracker with one button.
- **Combat tracker**: roll initiative, step through turns and rounds, and track hit points.
  - Conditions can have a number of turns, which counts down by itself.
  - Downed players roll death saves, and dead ones are skipped. Damage reminds you of concentration.
  - Every step can be undone with Ctrl+Z, and the fight is still there after you close the app.
- **Encounter builder**: add monsters by challenge rating and see how hard the fight is for your party, then send them to the combat tracker.
- **Dice and names**: roll notation like `2d6+1d4-1`, and generate names for characters, places and taverns.

| Campaigns | Encounter builder | Dice and names |
| :-- | :-- | :-- |
| ![Campaign notes](docs/screenshots/campaigns.png) | ![Encounter difficulty](docs/screenshots/encounter.png) | ![Dice rolls and generated names](docs/screenshots/dice-and-names.png) |

## Run it

You need Windows 10 or later and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
git clone https://github.com/Luppole/DMHelper.git
cd DMHelper
dotnet run --project DMHelper.App
```

## Where campaigns are stored

Each campaign is a JSON file in `Documents\DMHelper\Campaigns`, so you can back it up or share it. The current fight is in `Documents\DMHelper\combat.json`.

To use a Firebase Realtime Database instead, set `Storage` to `Firebase` in `DMHelper.App/appsettings.json` and set `DatabaseUrl` to your database. The app does not sign in, so the database rules must allow access, and anyone with the address could then read or change the campaigns.

## Code

| Project | What it holds |
| :-- | :-- |
| `DMHelper.Core` | Models, rules, storage and view models, with no Windows dependency |
| `DMHelper.App` | The WPF window and screens |
| `DMHelper.Core.Tests` | Tests for the rules and view models, which run on any system |
| `DMHelper.App.Tests` | Opens every screen, on Windows only |

Run the tests with `dotnet test`.
