# TODO

Planned work. Finished items move to [CHANGELOG.md](CHANGELOG.md).

## Before release: check in the live game
These are covered by automated tests only.
- Pause on a route, and pause followed immediately by Start.
- Switch characters, and select the same one again, while the bot is running; chat
  triggers should still work afterwards.
- Record a route and switch characters while recording.
- Cast short and long spells, including interrupted ones.

## Known gaps
- Two EasyFarm windows attached to the same client share one addon connection, so closing
  one cuts off the other's chat. The addon's `disconnect` command would need the token.
- Some instanced wave battlefields do not expose monsters the way other zones do, so no
  targets are found there.

## Planned features
- More farming modes (FoV, GoV, Dynamis)
- Detection avoidance
- Inventory control
