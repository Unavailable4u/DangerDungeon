// The Dungeon Master's server. The game sends counts of what the player did; this asks an AI
// which traps to build and what to say, checks the answer and sends it back.
// The API key lives here as a secret. The game never sees it.
//
// Only fixed words and whole numbers from the request reach the AI, so nobody can use this
// public address to ask it anything else.

const GROQ_URL = "https://api.groq.com/openai/v1/chat/completions";
const DEFAULT_MODEL = { groq: "openai/gpt-oss-20b", workersAi: "@cf/openai/gpt-oss-20b" };
const TIMEOUT = { groq: 3000, workersAi: 4500 }; // together less than the game is willing to wait
const DEFAULT_DAILY_CAP = 500;
const MAX_BODY = 4000;
const MAX_LINE = 100;

const COUNTERABLE = ["jump", "slide", "blink", "fight"];
const MOVES = [...COUNTERABLE, "wait", "loot", "skip", "walk"];
const PLACES = ["beam", "monster", "pit", "treasure", "tunnel", "spikes"];

// What each trap does, so the AI can talk about it. These must match Segment2.cs and Segment3.cs.
const TRAPS = {};
TRAPS[2] = {
  beam: {
    jump: "behind a low beam, a cracked floor falls into spikes when you land on it",
    slide: "behind a low beam, hidden spikes rise if you slide",
    blink: "behind a low beam, hidden spikes rise if you blink",
    fight: "behind a low beam stands an armoured guard that takes many hits",
  },
  monster: {
    jump: "a patrolling monster under a low ceiling full of spikes",
    slide: "a patrolling monster, then hidden spikes that rise if you slide",
    blink: "a patrolling monster, then hidden spikes that rise if you blink",
    fight: "an armoured monster that takes many hits",
  },
  pit: {
    jump: "a spike pit whose middle stone crumbles soon after you stand on it",
    slide: "a spike pit, then hidden spikes that rise if you slide",
    blink: "a spike pit, then hidden spikes that rise if you blink",
    fight: "a spike pit, then an armoured monster",
  },
};
TRAPS[3] = {
  beam: {
    jump: "a low beam under a ceiling of spikes: hopping it kills, sliding under is safe",
    slide: "hidden spikes rise under a low beam if you slide",
    blink: "past a low beam, a wide bed of hidden spikes rises if you blink",
    fight: "past a low beam wait two armoured guards",
  },
  monster: {
    jump: "two patrolling monsters under a long low ceiling full of spikes",
    slide: "two monsters with hidden spikes between them that rise if you slide",
    blink: "two monsters with hidden spikes between them that rise if you blink",
    fight: "two monsters in spiked armour: hitting one while its spikes are out hurts you",
  },
  pit: {
    jump: "a wide spike pit with two stones that both crumble underfoot",
    slide: "a wide spike pit, then hidden spikes that rise if you slide",
    blink: "a wide spike pit where spikes rise on the second stone if you blink",
    fight: "a wide spike pit, then a monster in spiked armour",
  },
};

// "one" and "once" are left out: they are usually not counting anything
const NUMBER_WORDS =
  /\b(two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|(thir|four|fif|six|seven|eigh|nine)teen|twenty|thirty|forty|fifty|sixty|seventy|eighty|ninety|hundred|thousand|dozen|twice|thrice|half|percent)s?\b/i;

const CORS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type",
  "Access-Control-Max-Age": "86400",
};

export default {
  async fetch(request, env) {
    const path = new URL(request.url).pathname;

    if (request.method === "OPTIONS") return new Response(null, { status: 204, headers: CORS });
    if (request.method === "GET" && path === "/") {
      return reply({ ok: true, groqKey: Boolean(env.GROQ_API_KEY), workersAi: Boolean(env.AI) });
    }
    if (request.method !== "POST" || path !== "/plan") return reply({ error: "not found" }, 404);

    // Per visitor
    if (env.LIMITER) {
      const visitor = request.headers.get("CF-Connecting-IP") || "unknown";
      const { success } = await env.LIMITER.limit({ key: visitor });
      if (!success) return reply({ error: "too many requests" }, 429);
    }

    const facts = await readFacts(request);
    if (!facts) return reply({ error: "bad request" }, 400);

    // For everybody together. If the counter cannot be reached, nothing is spent.
    if (!(await takeFromBudget(env))) return reply({ error: "daily limit reached" }, 429);

    for (const provider of providers(env)) {
      try {
        const plan = checkPlan(await provider.ask(facts, env), facts);
        if (plan) return reply({ ...plan, source: provider.name });
        console.log(provider.name + ": unusable answer");
      } catch (error) {
        console.log(provider.name + ": " + error.message);
      }
    }
    return reply({ error: "no plan" }, 502);
  },
};

// Counts the day's AI requests, so a public address cannot use up the whole allowance
export class Budget {
  constructor(state) {
    this.state = state;
  }

  async fetch(request) {
    const cap = Number(new URL(request.url).searchParams.get("cap"));
    const day = new Date().toISOString().slice(0, 10);
    let used = await this.state.storage.get("used");
    if (!used || used.day !== day) used = { day, count: 0 };
    if (used.count >= cap) return Response.json({ ok: false });

    used.count++;
    await this.state.storage.put("used", used);
    return Response.json({ ok: true });
  }
}

function reply(data, status = 200) {
  return Response.json(data, { status, headers: CORS });
}

async function takeFromBudget(env) {
  if (!env.BUDGET) return false;
  const set = Number(env.DAILY_CAP);
  const cap = env.DAILY_CAP !== undefined && Number.isFinite(set) ? set : DEFAULT_DAILY_CAP;
  try {
    const counter = env.BUDGET.get(env.BUDGET.idFromName("daily"));
    const answer = await counter.fetch("https://budget/take?cap=" + cap);
    return (await answer.json()).ok === true;
  } catch (error) {
    console.log("budget: " + error.message);
    return false;
  }
}

// ---- What the game sent ----

const whole = (value) => (Number.isInteger(value) && value >= 0 ? Math.min(value, 99999) : 0);

// Builds a fresh object out of known words and numbers only
async function readFacts(request) {
  let body;
  try {
    const text = await request.text();
    if (text.length > MAX_BODY) return null;
    body = JSON.parse(text);
  } catch {
    return null;
  }
  if (!body || !Array.isArray(body.moves)) return null;

  const moves = {};
  for (const entry of body.moves) {
    if (!entry || !MOVES.includes(entry.move)) continue;
    const offered = whole(entry.offered);
    moves[entry.move] = { chosen: Math.min(whole(entry.chosen), offered), offered };
  }

  // A trap may only punish a move the player has really used
  const allowed = COUNTERABLE.filter((move) => moves[move]?.chosen > 0);
  if (allowed.length === 0) return null;

  const recent = (Array.isArray(body.recent) ? body.recent : [])
    .filter((r) => r && PLACES.includes(r.place) && MOVES.includes(r.move))
    .slice(-12)
    .map((r) => ({ place: r.place, move: r.move, died: r.died === true }));

  // An older copy of the game sends no segment number: it only ever asks about segment 2
  const segment = body.segment === 3 ? 3 : 2;
  const since =
    segment === 2
      ? {}
      : {
          lastHabit: COUNTERABLE.includes(body.lastHabit) ? body.lastHabit : "",
          lastTraps: (Array.isArray(body.lastTraps) ? body.lastTraps : [])
            .filter((move) => COUNTERABLE.includes(move))
            .slice(0, 3),
          lastDeaths: whole(body.lastDeaths),
        };

  return {
    segment,
    ...since,
    allowed,
    habit: allowed.includes(body.habit) ? body.habit : "",
    moves,
    recent,
    deaths: whole(body.deaths),
    jumps: whole(body.jumps),
    slides: whole(body.slides),
    blinks: whole(body.blinks),
    swings: whole(body.swings),
    idleSeconds: whole(body.idleSeconds),
  };
}

// ---- Asking ----

function providers(env) {
  const list = [];
  if (env.GROQ_API_KEY) list.push({ name: "groq", ask: askGroq });
  if (env.AI) list.push({ name: "workers-ai", ask: askWorkersAi });
  return list;
}

function messages(facts) {
  const { segment, allowed, habit, ...played } = facts;

  let choosing = "Pick freely.";
  if (habit) {
    choosing = `Their habit is "${habit}": at least two of the three places must punish it. ` +
      "The third is your pick: guess what they will try next.";
  } else if (allowed.length > 1) {
    choosing = "There is no clear habit yet: do not punish the same move in all three places.";
  }

  const placeholders = allowed.map((move) => `{${move}}`).join(", ");
  const system = [
    "You are the Dungeon Master, the boss of a 2D platformer.",
    ...watched(segment, habit),
    "Now choose which move to punish at each of three places ahead: beam, monster and pit.",
    choosing,
    `Only these moves may be punished: ${allowed.join(", ")}.`,
    "",
    "Then write your words:",
    "- gate: one line you say as you reshape the path.",
    "- beamLines, monsterLines, pitLines: two different lines for each place,",
    "  said just after the trap there has killed the player.",
    "Every line: at most 80 characters, plain English, sharp and playful, about the game only.",
    "Claim only what the facts show. Never write digits or number words.",
    `To quote how often they used a move, write ${placeholders}. The game replaces it with`,
    `words like "4 of 5", so write it like: "You jumped {jump} times."`,
    "",
    'Answer with JSON only: {"beam":"","monster":"","pit":"","gate":"",' +
      '"beamLines":["",""],"monsterLines":["",""],"pitLines":["",""]}',
  ].join("\n");

  const traps = {};
  for (const [place, byMove] of Object.entries(TRAPS[segment])) {
    traps[place] = Object.fromEntries(allowed.map((move) => [move, byMove[move]]));
  }

  return [
    { role: "system", content: system },
    { role: "user", content: JSON.stringify({ facts: played, traps }) },
  ];
}

// What has happened so far, in the boss's own terms
function watched(segment, habit) {
  if (segment === 2) return ["You watched the player cross the first part of your dungeon."];
  return [
    "You rebuilt the second part of your dungeon to trap the player, and they got through it.",
    "In the facts, lastHabit is what you punished last time (empty: no clear habit),",
    "lastTraps are the moves you set traps against, and lastDeaths is how often they died there.",
    habit ? `Lately their habit is "${habit}".` : "Lately they have no clear habit.",
    "Your gate line should react to that: sulk if they never died, act surprised if their",
    "habit changed, mock them if it did not.",
  ];
}

function schema(allowed) {
  const move = { type: "string", enum: allowed };
  const line = { type: "string" };
  const lines = { type: "array", items: line };
  const properties = {
    beam: move, monster: move, pit: move, gate: line,
    beamLines: lines, monsterLines: lines, pitLines: lines,
  };
  return { type: "object", properties, required: Object.keys(properties), additionalProperties: false };
}

async function askGroq(facts, env) {
  const response = await fetch(GROQ_URL, {
    method: "POST",
    headers: { Authorization: "Bearer " + env.GROQ_API_KEY, "Content-Type": "application/json" },
    body: JSON.stringify({
      model: env.GROQ_MODEL || DEFAULT_MODEL.groq,
      messages: messages(facts),
      temperature: 0.9,
      max_completion_tokens: 1500,
      reasoning_effort: "low",
      include_reasoning: false,
      response_format: {
        type: "json_schema",
        json_schema: { name: "dungeon_plan", strict: true, schema: schema(facts.allowed) },
      },
    }),
    signal: AbortSignal.timeout(TIMEOUT.groq),
  });
  if (!response.ok) {
    throw new Error("HTTP " + response.status + " " + (await response.text()).slice(0, 200));
  }
  return (await response.json()).choices?.[0]?.message?.content;
}

async function askWorkersAi(facts, env) {
  let timer;
  const tooSlow = new Promise((_, reject) => {
    timer = setTimeout(() => reject(new Error("timed out")), TIMEOUT.workersAi);
  });
  try {
    const run = env.AI.run(env.CF_MODEL || DEFAULT_MODEL.workersAi, {
      messages: messages(facts),
      max_tokens: 2000,
    });
    return textOf(await Promise.race([run, tooSlow]));
  } finally {
    clearTimeout(timer);
  }
}

// Workers AI models do not all answer in the same shape
function textOf(result) {
  if (typeof result?.response === "string") return result.response;
  if (result?.response) return JSON.stringify(result.response);
  const chat = result?.choices?.[0]?.message?.content;
  if (typeof chat === "string") return chat;
  for (const item of result?.output ?? []) {
    for (const part of item.content ?? []) {
      if (part.type === "output_text") return part.text;
    }
  }
  return "";
}

// ---- Checking the answer ----

// Returns null if the traps break the rules. A bad line is only blanked: the game has its own.
function checkPlan(text, facts) {
  if (typeof text !== "string") return null;
  let raw;
  try {
    raw = JSON.parse(text.slice(text.indexOf("{"), text.lastIndexOf("}") + 1));
  } catch {
    return null;
  }

  const traps = [raw.beam, raw.monster, raw.pit];
  if (!traps.every((move) => facts.allowed.includes(move))) return null;
  if (facts.habit && traps.filter((move) => move === facts.habit).length < 2) return null;
  if (!facts.habit && facts.allowed.length > 1 && new Set(traps).size === 1) return null;

  const clean = (line) => cleanLine(line, facts.allowed);
  const cleanAll = (lines) => (Array.isArray(lines) ? lines : []).map(clean).filter(Boolean).slice(0, 2);
  return {
    beam: raw.beam,
    monster: raw.monster,
    pit: raw.pit,
    gate: clean(raw.gate),
    beamLines: cleanAll(raw.beamLines),
    monsterLines: cleanAll(raw.monsterLines),
    pitLines: cleanAll(raw.pitLines),
  };
}

function cleanLine(value, allowed) {
  if (typeof value !== "string") return "";
  const line = value
    .replace(/[\u2018\u2019]/g, "'")
    .replace(/[\u201C\u201D]/g, '"')
    .replace(/[\u2010-\u2015]/g, "-")
    .replace(/\u2026/g, "...")
    .replace(/\s+/g, " ")
    .trim()
    .replace(/^"+|"+$/g, "");
  if (!line || line.length > MAX_LINE || !/^[\x20-\x7E]*$/.test(line)) return "";

  // Numbers may only come from the game, through the placeholders
  const bare = line.replace(/\{(\w+)\}/g, (match, move) => (allowed.includes(move) ? "" : match));
  if (/[0-9<>{}]/.test(bare) || NUMBER_WORDS.test(bare)) return "";
  return line;
}
