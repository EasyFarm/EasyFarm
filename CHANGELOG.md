# Changelog

Meaningful changes, newest first. Planned work is in [TODO.md](TODO.md).

## 2.0.0 (unreleased)

EasyFarm runs on .NET 10 and reads the game through FFXI.Memory, because the EliteMMO
DLLs no longer work with the current game client.

### Breaking changes
- Windower 4 is required. Ashita is no longer supported.
- The x86 .NET 10 Desktop Runtime is required, even on 64-bit Windows.
- Actions with a chat trigger, and recovering from "Unable to see" messages, need the
  EasyFarm Windower addon.

Existing `.eup` settings and `.ewl` routes still load.

### Changed
- The repository uses the same layout as Cure Please and VanaScope: `src/` for the
  application, `tests/` for the tests.
- The first-person view is set directly instead of with key presses, which kept flipping
  the camera while running.
- Completed and interrupted casts are detected from the cast bar.
- MvvmLight, Ninject and Extended.Wpf.Toolkit are replaced by CommunityToolkit.Mvvm,
  Microsoft.Extensions.DependencyInjection and MahApps.Metro 2.

### Fixed
- Selecting the same client again no longer cuts off the chat feed.
- A position recorded while switching characters no longer ends up in the next
  character's route.
- An unreadable profile is kept as a `.bad` file. If that copy cannot be made, settings are
  not saved automatically for that character, so the original stays intact.
- Pausing, restarting and switching characters wait for the bot's threads to end.
- Very short casts are no longer mistaken for interrupted ones.
- The bot keeps running through zoning and temporary read errors.
- Units are read from the selected client after switching characters.
- The Circular route option and the character picker filter work again.

### Removed
- The EliteMMO DLLs, the library updater and the old build scripts.
