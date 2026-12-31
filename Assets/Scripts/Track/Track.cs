using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class Track : MonoBehaviour
{
    [Header("Circuit generation")]
    [Range(1, 60)] public int minStraightSeconds = 5;
    [Range(1, 60)] public int maxStraightSeconds = 10;
    [Range(0, 64)] public int minLeftTurns = 4;
    [Range(0, 64)] public int minRightTurns = 4;
    public int seed = 42;

    [Header("Preview")]
    [Tooltip("Metres per second. The circuit scales to preserve straight times.")]
    [Range(10, 90)] public float speed = 38;
    public bool paused;
    [Range(0, 1)] public float lapPosition;
    [Range(-1, 1)] public float lateralOffset;

    public float LapLength => (float)(route?.length ?? 0);
    public int CompletedLaps { get; private set; }
    public event Action<int> LapCompleted;

    const int ViewHeight = 270, RoadRows = 146;
    const float CameraSetback = 14f;
    Circuit route;
    double progress;
    (int minTime, int maxTime, int left, int right, int seed, float speed) settings;
    (Circuit route, float distance, float offset) lastFrame;
    Texture2D surface;
    SpriteRenderer screen;

    void OnValidate()
    {
        maxStraightSeconds = Max(minStraightSeconds, maxStraightSeconds);
        speed = Clamp(speed, 10, 90);
    }

    void LateUpdate()
    {
        Camera camera = Camera.main;
        if (!camera || !camera.orthographic) return;

        UpdateLap();
        int width = Clamp(RoundToInt(ViewHeight * camera.aspect), 120, 1200);
        if (!screen || surface.width != width) CreateSurface(width);
        float height = camera.orthographicSize * 2;
        if (screen.transform.localScale.y != height) screen.transform.localScale = Vector3.one * height;

        float distance = (float)(progress * route.length) - CameraSetback;
        if (lastFrame == (route, distance, lateralOffset)) return;
        Draw(distance, width);
        lastFrame = (route, distance, lateralOffset);
    }

    void UpdateLap()
    {
        var current = (minStraightSeconds, maxStraightSeconds, minLeftTurns, minRightTurns, seed, speed);
        if (route == null || current != settings)
        {
            settings = current;
            route = new Circuit(minStraightSeconds, maxStraightSeconds, minLeftTurns, minRightTurns, seed, speed);
            CompletedLaps = 0;
        }
        // Keep full precision between edits to the lap slider.
        if ((float)progress != lapPosition) progress = lapPosition == 1 ? 0 : lapPosition;
        if (paused || !Application.IsPlaying(gameObject)) return;

        progress += speed * (double)Time.deltaTime / route.length;
        while (progress >= 1)
        {
            progress -= 1;
            CompletedLaps++;
            LapCompleted?.Invoke(CompletedLaps);
        }
        lapPosition = (float)progress;
    }

    void CreateSurface(int width)
    {
        ClearSurface();
        const HideFlags hidden = HideFlags.HideAndDontSave;
        var child = new GameObject("Circuit preview") { hideFlags = hidden };
        child.transform.SetParent(transform, false);
        screen = child.AddComponent<SpriteRenderer>();
        screen.sortingOrder = -100;
        surface = new Texture2D(width, RoadRows, TextureFormat.RGBA32, false)
        { hideFlags = hidden, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        // Align the cropped texture with the bottom of the view.
        var pivot = new Vector2(.5f, ViewHeight * .5f / RoadRows);
        var rect = new Rect(0, 0, width, RoadRows);
        screen.sprite = Sprite.Create(surface, rect, pivot, ViewHeight, 0, SpriteMeshType.FullRect);
        screen.sprite.hideFlags = hidden;
        lastFrame = default;
    }

    void OnDisable() => ClearSurface();

    void ClearSurface()
    {
        CoreUtils.Destroy(surface);
        if (!screen) return;
        CoreUtils.Destroy(screen.sprite);
        CoreUtils.Destroy(screen.gameObject);
        screen = null;
    }

    void Draw(float distance, int width)
    {
        var pixels = surface.GetPixelData<Color32>(0).AsSpan();
        var origin = route.At(distance);
        double rightX = Math.Cos(origin.angle), rightY = -Math.Sin(origin.angle);
        float focus = Min(235, width * .49f);

        // Project the centreline onto each row relative to the camera's heading.
        for (int y = 0; y < RoadRows; y++)
        {
            float scale = (RoadRows - y) / 3.2f;
            float metres = distance + focus / scale;
            var ahead = route.At(metres);
            float offset = (float)((ahead.x - origin.x) * rightX + (ahead.y - origin.y) * rightY);
            float center = width / 2 + scale * (offset - 3 * lateralOffset);
            DrawRow(pixels.Slice(y * width, width), center, scale, Repeat(metres, LapLength));
        }
        surface.Apply(false);
    }

    static void DrawRow(Span<Color32> row, float center, float scale, float metres)
    {
        int stripe = FloorToInt(metres / 4);
        bool odd = stripe % 2 != 0;
        float halfWidth = 4.5f * scale;
        row.Fill(ColorFromRgb(odd ? 0x68b951 : 0x76c458));
        Band(row, center, halfWidth, odd ? 0x494657 : 0x504d5e);
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = center + side * halfWidth;
            Band(row, edge, scale * .25f, odd ? 0xfff4da : 0xe83946);
            Band(row, edge - side * scale * .36f, scale * .055f, 0xfff4da);
            if (stripe % 4 < 2) Band(row, center + side * halfWidth / 3, scale * .065f, 0xffedd3);
        }

        // The first 1.5 metres of each lap form the checkered finish line.
        if (metres >= 1.5f) return;
        int checkerRow = FloorToInt(metres * 2);
        for (int i = -8; i < 8; i++)
        {
            int color = (i + checkerRow) % 2 == 0 ? 0xfff9e6 : 0x212032;
            Band(row, center + (i + .5f) * scale * .5f, scale * .25f, color);
        }
    }

    static void Band(Span<Color32> row, float center, float halfWidth, int color)
    {
        int left = Max(0, RoundToInt(center - halfWidth));
        int right = Min(row.Length, RoundToInt(center + halfWidth));
        if (left < right) row.Slice(left, right - left).Fill(ColorFromRgb(color));
    }

    static Color32 ColorFromRgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
}

// Each section is a straight followed by a 90-degree arc. Heading zero faces +Y.
internal sealed class Circuit
{
    struct Section
    {
        public double distance, straight, curvature, sin, cos;
        public (double x, double y, double angle) start;

        public (double x, double y, double angle) Sample(double metres)
        {
            double along = Math.Min(metres, straight);
            double x = start.x + along * sin;
            double y = start.y + along * cos;
            if (metres <= straight) return (x, y, start.angle);

            double angle = start.angle + (metres - straight) * curvature;
            x += (cos - Math.Cos(angle)) / curvature;
            y += (Math.Sin(angle) - sin) / curvature;
            return (x, y, angle);
        }
    }

    readonly Section[] sections;
    readonly double finish;
    int sectionIndex;
    public readonly double length;

    public Circuit(int minSeconds, int maxSeconds, int minLeft, int minRight, int seed, double pace)
    {
        // Four rotated copies close the loop. Each quarter adds one net turn in the dominant direction.
        int sign = minLeft > minRight ? -1 : 1;
        int pairs = Math.Max(Math.Min(minLeft, minRight), Math.Max(minLeft, minRight) - 4);
        int count = 2 * ((pairs + 3) / 4) + 1;
        var random = new System.Random(seed);
        var seconds = new int[count];
        seconds[0] = maxSeconds;
        for (int i = 1; i < count; i += 2)
        {
            // Shorter sideways steps keep opposite sides of the loop apart.
            int a = i == 1 ? minSeconds : random.Next(minSeconds, maxSeconds + 1);
            int b = random.Next(minSeconds, maxSeconds + 1);
            seconds[i] = Math.Min(a, b);
            seconds[i + 1] = Math.Max(a, b);
        }

        sections = new Section[4 * count];
        finish = maxSeconds * pace / 2;
        double radius = Math.Max(24, pace * 1.6);
        (double x, double y, double angle) pose = default;
        for (int i = 0; i < sections.Length; i++)
        {
            int step = i % count;
            int duration = count == 1 && i % 2 == 1 ? minSeconds : seconds[step];
            sections[i] = new Section
            {
                start = pose,
                distance = length,
                straight = duration * pace,
                sin = Math.Sin(pose.angle),
                cos = Math.Cos(pose.angle),
                curvature = (step % 2 == 0 ? sign : -sign) / radius
            };
            double size = sections[i].straight + Math.PI / 2 * radius;
            pose = sections[i].Sample(size);
            length += size;
        }
    }

    public (double x, double y, double angle) At(double metres)
    {
        double distance = (metres + finish) % length;
        if (distance < 0) distance += length;
        // Consecutive scanlines usually land in the same section.
        while (sectionIndex > 0 && distance < sections[sectionIndex].distance) sectionIndex--;
        while (sectionIndex + 1 < sections.Length && distance >= sections[sectionIndex + 1].distance) sectionIndex++;
        ref Section section = ref sections[sectionIndex];
        return section.Sample(distance - section.distance);
    }

    public void ResetTrack()
    {
        // progress = 0;
        // lapPosition = 0;
        // CompletedLaps = 0;
        // paused = true;

        // lastFrame = default;
    }
}
