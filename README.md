# DangerDungeon

**The dungeon is watching you.**

A 2D side-view dungeon game in which the boss watches how you play, rebuilds the
path ahead to counter your habits, and taunts you about them. Made in Unity
`6000.7.1f1` (URP 2D) for the web, for the Respawn Hackathon (AI in Play track).

Status: patch 12. Three segments that keep adapting, then a fight with the boss, powers for
both sides and a rank, with an AI Dungeon Master that picks the traps and writes the taunts.

All art is drawn by code when Play starts (`Assets/Game/Scripts/Art/`), so there are no image
files and nothing third-party.

- [Game design](docs/DESIGN.md): what we are building
- [Patch roadmap](docs/PATCHES.md): the order we build it in, and how to apply and test each patch

## AI Dungeon Master
The game asks a small Cloudflare Worker, which asks an AI model (Groq, with Cloudflare
Workers AI as backup). Set it up once with [server/README.md](server/README.md), then put the
Worker's address in `AiServerUrl` in `Assets/Game/Scripts/GameConfig.cs`.

Without an address, or if the AI is slow or fails, the game runs on its own rules.

## Build for the web
In Unity choose **DangerDungeon > Build for Web**. The upload file is `Builds/DangerDungeon-web.zip`.
