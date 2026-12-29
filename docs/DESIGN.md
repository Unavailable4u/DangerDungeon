# Game design

## One line
The dungeon boss watches you play, changes the path ahead to counter your style,
and mocks you for it.

## Feel
- 2D side-view action platformer.
- Dark silhouettes with layered parallax backgrounds (the style family of Ninja Arashi).
- Dungeon, gate and boss atmosphere inspired by Solo Leveling.
- Troll traps that punish expectations, in the spirit of Level Devil.
- All characters, names, art and sound are our own or licensed. Nothing is copied.

## Player moves
| Move | Notes |
|---|---|
| Run | Left and right |
| Jump | Forgiving: short grace time after leaving a ledge, early presses are remembered |
| Dash | One button. On the ground it is a low **slide**. In the air it is a short **blink**. Either one cuts down any small enemy it passes through |
| Attack | Short melee swing. Quick swings chain into a three-cut combo (looks only) |

## A level
`Segment 1 -> Gate -> Segment 2 -> Gate -> Segment 3 -> Gate -> Boss`

- Segment 1 observes. It has 5-6 obstacles, each with at least two ways through.
- Each later segment is assembled from hand-made trap pieces, chosen from what the player did.
- The first change must be visible within the first minute of play.
- Dying restarts from the last gate, instantly.
- Retrying a segment keeps the same layout, so the player can learn it.

## Obstacles that reveal style
| Obstacle | Ways through | What it tells us |
|---|---|---|
| Spike pit | Jump / blink / wait for the moving platform | Jumper, shortcut taker, cautious |
| Blocking monster | Fight / jump over / dash through | Aggressive, avoider, slider or blinker |
| Loot chest beside the path | Open it / walk on | Greedy or focused |

All routes must be similarly tempting, or everyone picks the same one and we learn nothing.
A monster cut down by a dash still counts as a slide or blink, not a fight.

## Small enemies
| Enemy | Character |
|---|---|
| Goblin cutthroat | The fastest |
| Shadow demon | In between |
| Skeleton swordsman | Slow and steady |
| Armoured knight | Slowest, takes more hits |

They pace their post until they see you, flash a "!", pause a moment, then come straight at you.
They do not walk off ledges or through walls.

## Counters
| Habit | Dungeon or boss answers with | Player's way out |
|---|---|---|
| Jumps over everything | Landing floor collapses, ceiling spikes | Slide or wait |
| Dashes often | Oil or ice, spikes where the dash ends | Jump the patch, set the oil on fire |
| Attacks up close | Spiked armour | Heavy or timed hit |
| Waits and creeps | Floor crumbles from behind | Keep moving |
| Rushes the door | Door moves | Look before committing |
| Grabs all loot | A chest is a monster | Attack it first, or skip it |

## Fairness rules
1. Every layout has at least one way through.
2. A counter never fully disables a move.
3. Every trap has a tell, or can be learned after one death.
4. A habit needs at least 3 samples and over half of the choices before we act on it.
5. Taunts state only things the player really did.

## The boss
The boss is the Dungeon Master: the face of the AI. He is an orc warlord with a two-bladed axe,
seen from the side like everything else.

- **At a gate (3-4 s, skippable):** he sits on his throne, watches a replay of your
  last segment in a magic mirror, smirks, and throws a spark that reshapes the next segment.
- **On death:** he taunts you with the real data.
  Example: "5 of 6 obstacles, you jumped. You love jumping, don't you?"
- **Mood:** laughs when you die, sulks when you dodge a trap, is surprised when you change style.
- **Final fight:** he breaks the mirror, steps down and fights with counters to your habits.

## Boss fight
| You do | Kick | Result |
|---|---|---|
| Tap jump | Flying kick | Quick hit to his body (2) |
| Dash on the ground | Leg sweep | He falls; the next kick gets +1 (1) |
| Hold jump | Rolling kick | Heavy hit to his head (3) |

- A jump is a kick only when you are close and facing him. Facing away, it is a plain jump.
- He guards one spot at a time, 70% of the time the one you use most. A blocked kick does nothing.
- His attacks warn first, each with its own wind-up: overhead slam and shockwave (jump), axe drawn
  back for a sweep (slide), thrown axe (move or blink), and, if you crowd him, a chop (get back).
- Your sword only rings off his armour. Kicks are what hurt him.
- Below half health his warnings and rests get shorter.

## Deaths and power
- Every 3 deaths in a level, **both sides** get a power.
- The boss picks one that answers your style. You pick 1 of 3.
- At most 3 tiers. After that the boss swaps powers instead of stacking them.
- Your powers: Extra Heart, Double Jump, Twin Blink, Iron Boots, Long Blade.
- His powers: Storm Step (answers jumping), Ember Trail (sliding), Snare (blinking), Blood Rage
  (fighting). The first three flash a warning before they strike.
- Fewer deaths earns a better rank. Starting values: S 0-2, A 3-5, B 6 or more.

## No accounts, no saves
Play from the browser with no login. A refresh or a new visitor starts from zero.

## Where the AI is
The game keeps simple counts (rules). The AI model chooses which counters to use
and writes the taunts.

- Input: a short summary of the player's recent choices.
- Output: strict JSON that picks trap IDs from an allowed list, plus one taunt.
- The game checks the output. If it is invalid, slow or missing, the rules decide instead.
- The API key stays on a small server. It is never in Unity or in this repository.
- The server has a rate limit and a spending cap, because its address is public.
- The AI never types a number. It writes placeholders such as `{jump}`, and the game fills in
  the real count. Lines containing numbers are thrown away.
