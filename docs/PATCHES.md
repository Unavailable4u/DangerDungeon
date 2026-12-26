# Patch roadmap

## How we work
1. Claude makes one patch file for one step below.
2. You apply it, open Unity and run the test list.
3. You send feedback. Claude fixes it with a follow-up patch.
4. We start the next step only after the current one is approved.

Claude cannot run Unity, so patches are **not compiled or play-tested before you get them**.
Your test is the first real test.

## Applying a patch
Stop Play mode in Unity. Then, in a terminal at the project folder:

```powershell
git status                      # commit or stash your own changes first
git pull
git am "$HOME\Downloads\NAME.patch"
git push
```

If `git am` fails, run `git am --abort` and send Claude the message it printed.

After Unity finishes importing, it may create `.meta` files for new files. Commit and push them:

```powershell
git add -A
git commit -m "Add Unity meta files"
git push
```

## Feedback to send
- Patch number
- What happened, and what you expected
- A screenshot of the Console if anything is red
- A short clip or description of how it feels (too floaty, too slow, too hard)

## Rules for every patch
- Unity `6000.7.1f1`, URP 2D, new Input System only.
- Levels and objects are built **from C# code at runtime**, so patches need no manual
  Inspector wiring and no hand-edited scene files.
- Domain reload on Play is turned off in this project, so static fields must be reset explicitly.
- No `PlayerPrefs` or save files.
- Tuning numbers live in one place.
- Images, audio and fonts go through Git LFS (see `.gitattributes`). Run `git lfs install` once.
- List every third-party asset and its licence in `docs/CREDITS.md`.

## Steps
| # | Patch | Done when you can |
|---|---|---|
| 01 | Movement in a grey-box room: run, jump, slide, blink | Move around and it feels good |
| 02 | Attack, health, death, instant respawn | Die and be back in under 2 seconds |
| 03 | Segment 1 with choice obstacles and a gate | Pass each obstacle in more than one way |
| 04 | Habit tracker with a debug panel (F1) | See your choices counted correctly |
| 05 | Trap pieces, adaptive segment 2 (rules only), death taunts | Jump a lot and get the floor trap and the right taunt |
| 06 | Throne scene: mirror replay and magic spark | See your own run on the mirror |
| 07 | First public web build | A friend can play from a link |
| 08 | AI Dungeon Master and server | AI picks traps and writes taunts, and the game still works with AI off |
| 09 | Segment 3 | Play a longer run that keeps adapting |
| 10 | Boss fight with counters | Win and lose against him |
| 11 | Death tiers, powers and ranks | Get a power after 3 deaths, as does the boss |
| 12 | Art: silhouettes and parallax | It no longer looks like a prototype |
| 13 | Sound, title screen, screen shake, polish | Start to finish without explanation |
| 14 | Balance and submission pack | Submit |

**If time runs short:** 01-08 is the core. Then add 10. Cut extra segments and powers first.

## Before submitting
- [ ] Check the hackathon rules on work done before the start date
- [ ] Public repository, no secrets
- [ ] Playable web link
- [ ] Gameplay video, slides, cover image
- [ ] Title, short and long description, tags, track (AI in Play)
