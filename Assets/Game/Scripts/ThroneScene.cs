using System;
using System.Collections.Generic;
using UnityEngine;

// The boss watches you in his mirror, thinks, then throws a spark that reshapes the path ahead.
public class ThroneScene : MonoBehaviour
{
    enum Phase { Off, FadeIn, Watch, Think, Cast, Throw, Reveal }

    static readonly Vector2 Room = new Vector2(-120f, 60f);
    static readonly Vector2 MirrorCenter = Room + new Vector2(3f, 0.2f);
    static readonly Vector2 MirrorSize = new Vector2(9f, 6f);
    static readonly Vector2 Window = new Vector2(12f, 8f);   // how much dungeon the mirror shows
    static readonly Color SparkColor = new Color(0.55f, 0.95f, 1f);

    Camera view;
    CameraFollow follow;
    Transform room;
    Transform arm;
    SpriteRenderer smirk;
    SpriteRenderer eyeLeft;
    SpriteRenderer eyeRight;
    SpriteRenderer ghost;
    SpriteRenderer ghostTrail;
    SpriteRenderer monster;
    readonly List<SpriteRenderer> blocks = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> sparks = new List<SpriteRenderer>();
    readonly List<GameObject> bursts = new List<GameObject>();

    List<MirrorFrame> frames;
    Vector2[] targets;
    Func<bool> ready;       // has the plan arrived?
    Func<string> words;     // what he says about it, or null
    bool skipped;
    Action reshape;
    Action finished;
    Phase phase = Phase.Off;
    float phaseStart;
    float sceneStart;
    float watchTime;
    float trailUntil;
    int lastFrame;
    Vector2 returnTo;
    bool reshaped;
    GUIStyle speech;

    public bool Playing => phase != Phase.Off;

    public void Init(Camera camera, CameraFollow cameraFollow)
    {
        view = camera;
        follow = cameraFollow;
    }

    // reshapePath builds the new traps; it is always called exactly once, even if skipped
    // planReady must turn true in the end, however long the player waits
    public void Play(List<MirrorFrame> replay, Vector2[] sparkTargets, Func<bool> planReady,
                     Func<string> gateLine, Action reshapePath, Action done)
    {
        if (room == null) BuildRoom();

        frames = replay;
        targets = sparkTargets;
        ready = planReady;
        words = gateLine;
        skipped = false;
        reshape = reshapePath;
        finished = done;
        reshaped = false;
        lastFrame = -1;
        watchTime = Mathf.Clamp(frames.Count * Time.fixedDeltaTime, 1.8f, 3f);
        sceneStart = Time.time;
        returnTo = view.transform.position;

        arm.localRotation = Quaternion.Euler(0f, 0f, -35f);
        smirk.enabled = false;
        SetEyes(new Color(1f, 0.25f, 0.25f));
        HideSparks();
        Enter(Phase.FadeIn);
    }

    public void Abort()
    {
        if (phase == Phase.Off) return;
        ClearBursts();
        HideSparks();
        phase = Phase.Off;
        follow.enabled = true;
    }

    void Enter(Phase next)
    {
        phase = next;
        phaseStart = Time.time;
    }

    void Update()
    {
        if (phase == Phase.Off) return;

        // A skip waits for the plan too, or the AI would never be heard by anyone in a hurry
        if (Time.time - sceneStart > 0.6f && PlayerInput2D.Read().SkipPressed) skipped = true;
        if (skipped && ready())
        {
            Finish();
            return;
        }

        float t = Time.time - phaseStart;
        switch (phase)
        {
            case Phase.FadeIn:
                if (t < 0.3f) return;
                follow.enabled = false;
                view.transform.position = new Vector3(Room.x, Room.y, -10f);
                Enter(Phase.Watch);
                break;

            case Phase.Watch:
                ShowFrame(t / watchTime);
                if (t >= watchTime) Enter(Phase.Think);
                break;

            case Phase.Think:
                // The mirror plays on until the plan is here
                if (ready()) Enter(Phase.Cast);
                else ShowFrame(Mathf.Repeat(t / watchTime, 1f));
                break;

            case Phase.Cast:
                smirk.enabled = true;
                SetEyes(SparkColor);
                arm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-35f, 35f, t / 0.35f));
                if (t >= (words() != null ? 1.8f : 0.7f)) Enter(Phase.Throw);   // time to read
                break;

            case Phase.Throw:
                Vector2 hand = Room + new Vector2(-4f, 0.4f);
                MoveSpark(Vector2.Lerp(hand, Room + new Vector2(13f, 3f), t / 0.45f));
                if (t < 0.45f) return;
                HideSparks();
                view.transform.position = new Vector3(returnTo.x, returnTo.y, -10f);
                Reshape();
                Enter(Phase.Reveal);
                break;

            case Phase.Reveal:
                Reveal(t);
                break;
        }
    }

    // Back in the dungeon: the camera looks ahead while the spark hits each new trap
    void Reveal(float t)
    {
        const float perTarget = 0.45f;
        int index = Mathf.Min((int)(t / perTarget), targets.Length - 1);
        float part = Mathf.Clamp01(t / perTarget - index);

        Vector2 from = index == 0 ? returnTo + new Vector2(0f, 6f) : targets[index - 1];
        Vector2 spark = Vector2.Lerp(from, targets[index], part);
        MoveSpark(spark);

        var goal = new Vector3(targets[index].x, returnTo.y, -10f);
        view.transform.position = Vector3.Lerp(view.transform.position, goal, 6f * Time.deltaTime);

        int arrived = Mathf.Min((int)((t + 0.05f) / perTarget), targets.Length);
        while (bursts.Count < arrived)
        {
            var burst = Shapes.Rectangle("Burst", transform, targets[bursts.Count], new Vector2(1.2f, 1.2f),
                                         new Color(SparkColor.r, SparkColor.g, SparkColor.b, 0.7f), 8);
            burst.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            bursts.Add(burst.gameObject);
            Destroy(burst.gameObject, 0.3f);
        }
        foreach (var burst in bursts)
        {
            if (burst != null) burst.transform.localScale += new Vector3(5f, 5f, 0f) * Time.deltaTime;
        }

        if (t >= perTarget * targets.Length + 0.35f) Finish();
    }

    void Reshape()
    {
        if (reshaped) return;
        reshaped = true;
        reshape?.Invoke();
    }

    void Finish()
    {
        Reshape();
        ClearBursts();
        HideSparks();
        phase = Phase.Off;
        follow.enabled = true;
        finished?.Invoke();
    }

    // ---- The mirror ----

    void ShowFrame(float progress)
    {
        if (frames.Count == 0) return;
        int index = Mathf.Clamp((int)(progress * frames.Count), 0, frames.Count - 1);
        var frame = frames[index];
        var focus = new Vector2(frame.Position.x, Mathf.Max(2f, frame.Position.y));
        float scale = MirrorSize.x / Window.x;
        Vector2 min = focus - Window * 0.5f;
        Vector2 max = focus + Window * 0.5f;

        int used = 0;
        foreach (var hit in Physics2D.OverlapAreaAll(min, max, ~0))
        {
            bool spikes = hit.GetComponent<Spikes>() != null;
            if (hit.isTrigger && !spikes) continue;
            if (hit.GetComponent<PlayerController>() != null) continue;
            if (used >= blocks.Count) break;

            var bounds = hit.bounds;
            var color = spikes ? new Color(0.9f, 0.3f, 0.3f) : new Color(0.5f, 0.45f, 0.65f);
            if (Place(blocks[used], bounds.min, bounds.max, min, max, focus, scale, color)) used++;
        }
        for (int i = used; i < blocks.Count; i++) blocks[i].enabled = false;

        float height = frame.Sliding ? GameConfig.SlideHeight : GameConfig.StandHeight;
        float feet = frame.Position.y - GameConfig.StandHeight * 0.5f;
        var half = new Vector2(GameConfig.BodyWidth * 0.5f, 0f);
        var bottomLeft = new Vector2(frame.Position.x, feet) - half;
        var topRight = new Vector2(frame.Position.x, feet + height) + half;
        Place(ghost, bottomLeft, topRight, min, max, focus, scale, new Color(1f, 0.9f, 0.5f));

        monster.enabled = false;
        if (frame.HasMonster)
        {
            Place(monster, new Vector2(frame.MonsterX - 0.45f, 0f), new Vector2(frame.MonsterX + 0.45f, 1.2f),
                  min, max, focus, scale, new Color(0.85f, 0.25f, 0.3f));
        }

        // A jump in position means a blink: leave an afterimage
        bool sameClip = lastFrame >= 0 && lastFrame < index && frames[lastFrame].Clip == frame.Clip;
        if (sameClip && Vector2.Distance(frames[lastFrame].Position, frame.Position) > 2f)
        {
            var before = frames[lastFrame].Position;
            Place(ghostTrail, before - new Vector2(0.4f, 0.8f), before + new Vector2(0.4f, 0.8f),
                  min, max, focus, scale, new Color(0.5f, 0.8f, 1f, 0.5f));
            trailUntil = Time.time + 0.25f;
        }
        if (Time.time > trailUntil) ghostTrail.enabled = false;
        lastFrame = index;
    }

    // Draws a world rectangle inside the mirror, cut off at the mirror's edges
    static bool Place(SpriteRenderer sprite, Vector2 from, Vector2 to, Vector2 min, Vector2 max,
                      Vector2 focus, float scale, Color color)
    {
        float left = Mathf.Max(from.x, min.x);
        float right = Mathf.Min(to.x, max.x);
        float bottom = Mathf.Max(from.y, min.y);
        float top = Mathf.Min(to.y, max.y);
        bool visible = right > left && top > bottom;
        sprite.enabled = visible;
        if (!visible) return false;

        var middle = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);
        sprite.transform.position = MirrorCenter + (middle - focus) * scale;
        sprite.transform.localScale = new Vector3((right - left) * scale, (top - bottom) * scale, 1f);
        sprite.color = color;
        return true;
    }

    // ---- The room ----

    void BuildRoom()
    {
        room = new GameObject("Throne room").transform;
        room.SetParent(transform, false);

        var dark = new Color(0.16f, 0.1f, 0.22f);
        var gold = new Color(0.85f, 0.7f, 0.3f);

        Part("Floor", 0f, -5f, 30f, 2f, new Color(0.2f, 0.18f, 0.27f), 0);
        Part("Step", -6f, -3.6f, 5f, 0.8f, new Color(0.3f, 0.27f, 0.38f), 1);
        Part("Throne back", -6f, -0.4f, 3.2f, 5.6f, new Color(0.35f, 0.1f, 0.14f), 1);
        Part("Throne seat", -6f, -2.4f, 3.8f, 0.7f, gold, 2);
        Part("Body", -6f, -1.1f, 1.8f, 2.2f, dark, 3);
        Part("Head", -6f, 0.7f, 1.3f, 1.2f, dark, 4);
        Tilted("Horn", -6.65f, 1.45f, 0.45f, 0.45f, 45f, gold, 3);
        Tilted("Horn", -5.35f, 1.45f, 0.45f, 0.45f, 45f, gold, 3);
        eyeLeft = Part("Eye", -6.28f, 0.82f, 0.24f, 0.14f, Color.white, 5);
        eyeRight = Part("Eye", -5.72f, 0.82f, 0.24f, 0.14f, Color.white, 5);
        Part("Mouth", -6f, 0.35f, 0.6f, 0.09f, new Color(0.9f, 0.85f, 0.8f), 5);
        smirk = Tilted("Smirk", -5.62f, 0.42f, 0.28f, 0.09f, 35f, new Color(0.9f, 0.85f, 0.8f), 5);

        arm = new GameObject("Arm").transform;
        arm.SetParent(room, false);
        arm.localPosition = Room + new Vector2(-5.2f, -0.5f);
        Shapes.Rectangle("Forearm", arm, new Vector2(0.7f, 0f), new Vector2(1.4f, 0.35f), dark, 6);

        Part("Mirror frame", 3f, 0.2f, MirrorSize.x + 0.6f, MirrorSize.y + 0.6f, gold, 0);
        Part("Mirror glass", 3f, 0.2f, MirrorSize.x, MirrorSize.y, new Color(0.1f, 0.08f, 0.2f), 1);

        for (int i = 0; i < 32; i++) blocks.Add(Part("Image", 3f, 0.2f, 1f, 1f, Color.white, 2));
        monster = Part("Image monster", 3f, 0.2f, 1f, 1f, Color.white, 3);
        ghostTrail = Part("Image trail", 3f, 0.2f, 1f, 1f, Color.white, 3);
        ghost = Part("Image player", 3f, 0.2f, 1f, 1f, Color.white, 4);

        for (int i = 0; i < 7; i++)
        {
            float size = 0.55f - i * 0.06f;
            var spark = Shapes.Rectangle("Spark", transform, Vector2.zero, new Vector2(size, size),
                                         new Color(SparkColor.r, SparkColor.g, SparkColor.b, 1f - i * 0.12f), 9);
            spark.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            spark.enabled = false;
            sparks.Add(spark);
        }
    }

    SpriteRenderer Part(string name, float x, float y, float width, float height, Color color, int order)
    {
        return Shapes.Rectangle(name, room, Room + new Vector2(x, y), new Vector2(width, height), color, order);
    }

    SpriteRenderer Tilted(string name, float x, float y, float width, float height, float angle,
                          Color color, int order)
    {
        var part = Part(name, x, y, width, height, color, order);
        part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        return part;
    }

    void SetEyes(Color color)
    {
        eyeLeft.color = color;
        eyeRight.color = color;
    }

    // The first piece leads, the rest trail behind it
    void MoveSpark(Vector2 head)
    {
        for (int i = sparks.Count - 1; i > 0; i--)
        {
            sparks[i].transform.position = sparks[i].enabled ? sparks[i - 1].transform.position : (Vector3)head;
            sparks[i].enabled = true;
        }
        sparks[0].transform.position = head;
        sparks[0].enabled = true;
    }

    void HideSparks()
    {
        foreach (var spark in sparks) spark.enabled = false;
    }

    void ClearBursts()
    {
        foreach (var burst in bursts)
        {
            if (burst != null) Destroy(burst);
        }
        bursts.Clear();
    }

    void OnGUI()
    {
        if (phase == Phase.Off) return;

        const float reference = 540f;
        float scale = Screen.height / reference;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (speech == null)
            speech = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, wordWrap = true };

        var previous = GUI.color;

        // Black bars make it read as a cutscene
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0f, 0f, width, 46f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, reference - 70f, width, 70f), Texture2D.whiteTexture);

        float t = Time.time - phaseStart;
        float fade = phase == Phase.FadeIn ? t / 0.3f : phase == Phase.Watch ? 1f - t / 0.3f : 0f;
        if (fade > 0f)
        {
            GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(fade));
            GUI.DrawTexture(new Rect(0f, 0f, width, reference), Texture2D.whiteTexture);
        }

        string line = null;
        if (phase == Phase.Watch) line = "\"Let me see that again...\"";
        else if (phase == Phase.Think && t > 0.2f) line = "\"Hmm. What would hurt you most?\"";
        else if (phase == Phase.Cast || phase == Phase.Throw || phase == Phase.Reveal)
            line = "\"" + (words() ?? "Good. Now walk THIS.") + "\"";
        if (line != null)
        {
            GUI.color = new Color(1f, 0.55f, 0.55f);
            GUI.Label(new Rect(width * 0.08f, reference - 68f, width * 0.84f, 66f), line, speech);
        }

        GUI.color = new Color(1f, 1f, 1f, 0.6f);
        GUI.Label(new Rect(width - 170f, 10f, 160f, 24f), "Enter: skip");
        GUI.color = previous;
    }
}
