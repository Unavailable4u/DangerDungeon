# Dungeon Master server

A Cloudflare Worker that holds the AI key, so the key is never in the game or in this repository.

The game sends counts of what the player did. The Worker asks **Groq**, or **Cloudflare
Workers AI** if Groq fails, which traps to build and what to say.

## Set it up (once)
You need [Node.js](https://nodejs.org) 22.19 or newer, a Cloudflare account and a Groq API key.
In PowerShell, from the project folder:

```powershell
cd server
npm install
npx wrangler login                        # opens the browser
npx wrangler deploy                       # prints the Worker's address
npx wrangler secret put GROQ_API_KEY      # paste the Groq key when asked
```

- If PowerShell says running scripts is disabled, type `npm.cmd` and `npx.cmd` instead.
- To use a Cloudflare API token instead of `wrangler login`, set `$env:CLOUDFLARE_API_TOKEN`
  first. The token needs permission to edit Workers.
- The first time, Cloudflare may ask you to choose a `workers.dev` name.
- Never write a key into a file that Git tracks.

Then paste the address into `AiServerUrl` in `Assets/Game/Scripts/GameConfig.cs`.

## Check it
Replace the address with yours.

```powershell
Invoke-RestMethod https://dangerdungeon-dm.YOURNAME.workers.dev/
```

`ok`, `groqKey` and `workersAi` should all be `True`. Then ask for a plan:

```powershell
$body = '{"habit":"jump","moves":[{"move":"jump","chosen":7,"offered":9},{"move":"slide","chosen":2,"offered":8}]}'
Invoke-RestMethod -Method Post -ContentType "application/json" -Body $body https://dangerdungeon-dm.YOURNAME.workers.dev/plan
```

You should get traps, lines and `source : groq`. If it says `workers-ai`, or you get an error,
run `npm run logs` in this folder, send the request again and read what was printed.

## Limits
| What | Value | Where to change it |
|---|---|---|
| Requests from one visitor | 10 a minute | `ratelimits` in `wrangler.jsonc` |
| Requests from everyone | 500 a day (UTC) | `DAILY_CAP` in `wrangler.jsonc` |
| Models | `gpt-oss-20b` on both | `GROQ_MODEL`, `CF_MODEL` in `wrangler.jsonc` |

One full run of the game makes two requests, one at each of the first two gates. Groq and Cloudflare also have their own free limits.
When anything runs out, the game carries on with its rules.

After changing `wrangler.jsonc` or anything in `src`, run `npx wrangler deploy` again. The key
stays saved.
Setting `DAILY_CAP` to `"0"` turns the AI off for everyone.

## Test
```powershell
npm test
```
