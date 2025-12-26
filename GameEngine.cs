using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public class GameEngine
{
    public int Width { get; }
    public int Height { get; }
    public List<Building> Buildings { get; } = new List<Building>();
    public List<Troop> Troops { get; } = new List<Troop>();
    public Queue<string> TrainingQueue { get; } = new Queue<string>();

    private int tileW = 64;
    private int tileH = 32;
    private Random rand;
    private float tickDelta = 0.1f; // Update() called every 0.1s from the UI timer
    // Camera and zoom
    public System.Drawing.PointF Camera { get; set; } = new PointF(0, 0);
    public float Zoom { get; set; } = 1f;
    private Image grassImage;
    private Image skyImage;
    private Image backgroundImage;

    public GameEngine(int w, int h)
    {
        Width = w; Height = h;
        // initial town center building
        rand = new Random();
        // try to load grass tile image (case-insensitive) and auto-trim transparent borders
        try
        {
            var assetsDir = "Assets";
            if (Directory.Exists(assetsDir))
            {
                var gfile = Directory.GetFiles(assetsDir)
                    .FirstOrDefault(f => Path.GetFileName(f).Equals("grass.png", StringComparison.OrdinalIgnoreCase));
                if (gfile != null)
                {
                    using var srcBmp = new Bitmap(gfile);
                    grassImage = TrimTransparentBorders(srcBmp);
                }
                // load sky and background if present
                var skyfile = Directory.GetFiles(assetsDir)
                    .FirstOrDefault(f => Path.GetFileName(f).Equals("sky.png", StringComparison.OrdinalIgnoreCase));
                if (skyfile != null)
                {
                    using var sb = new Bitmap(skyfile);
                    skyImage = new Bitmap(sb);
                }
                var bgfile = Directory.GetFiles(assetsDir)
                    .FirstOrDefault(f => Path.GetFileName(f).Equals("background.png", StringComparison.OrdinalIgnoreCase));
                if (bgfile != null)
                {
                    using var bb = new Bitmap(bgfile);
                    backgroundImage = new Bitmap(bb);
                }
            }
        }
        catch
        {
            grassImage = null;
        }

        // create town center using definitions (instant)
        var tc = new Building { X = w/2, Y = h/2, Type = "TownCenter", Level = 1 };
        var tcDef = BuildingRegistry.Get("TownCenter");
        tc.ApplyDefinition(tcDef);
        tc.IsConstructed = true;
        Buildings.Add(tc);
    }

    private static Bitmap TrimTransparentBorders(Bitmap src)
    {
        if (src == null) return null;
        int w = src.Width, h = src.Height;
        int left = w, top = h, right = -1, bottom = -1;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = src.GetPixel(x, y);
                if (c.A > 8) // treat near-transparent as transparent
                {
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < top) top = y;
                    if (y > bottom) bottom = y;
                }
            }
        }

        if (right < left || bottom < top)
        {
            // nothing non-transparent found, return a clone
            return new Bitmap(src);
        }

        int nw = right - left + 1;
        int nh = bottom - top + 1;
        var dest = new Bitmap(nw, nh, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dest))
        {
            g.DrawImage(src, new Rectangle(0, 0, nw, nh), new Rectangle(left, top, nw, nh), GraphicsUnit.Pixel);
        }
        return dest;
    }

    public void PlaceBuilding(int x, int y, string type)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return;
        if (Buildings.Exists(b => b.X==x && b.Y==y)) return;
        var b = new Building { X = x, Y = y, Type = type, Level = 1 };
        // apply definition (build time, capacity) from registry
        var def = BuildingRegistry.Get(type);
        if (def != null)
        {
            b.ApplyDefinition(def);
            // if build time > 0, set as under construction
            b.IsConstructed = b.BuildTimeSeconds <= 0f;
            if (!b.IsConstructed) b.RemainingBuildTime = b.BuildTimeSeconds;
        }
        else
        {
            // fallback: instant
            b.IsConstructed = true;
        }

        Buildings.Add(b);
    }

    // Determine whether the building can be upgraded according to TownCenter level
    public bool CanUpgradeBuilding(Building b)
    {
        if (b == null) return false;
        var def = BuildingRegistry.Get(b.Type);
        if (def == null) return false;

        // TownCenter upgrades follow its own definition limits
        if (string.Equals(b.Type, "TownCenter", StringComparison.OrdinalIgnoreCase))
        {
            return b.Level < def.levels.Count;
        }

        // For other buildings, the max allowed level is TownCenter.Level + 1, but cannot exceed defined levels
        var tc = Buildings.Find(x => string.Equals(x.Type, "TownCenter", StringComparison.OrdinalIgnoreCase));
        int tcLevel = tc?.Level ?? 1;
        int allowed = Math.Min(def.levels.Count, tcLevel + 1);
        return b.Level < allowed;
    }

    // Upgrade a building by one level (starts construction again if buildTime > 0). Returns true on success.
    public bool UpgradeBuilding(Building b)
    {
        if (b == null) return false;
        if (!CanUpgradeBuilding(b)) return false;

        b.Level++;
        var def = BuildingRegistry.Get(b.Type);
        if (def != null)
        {
            b.ApplyDefinition(def);
            b.IsConstructed = b.BuildTimeSeconds <= 0f;
            if (!b.IsConstructed) b.RemainingBuildTime = b.BuildTimeSeconds;
        }
        return true;
    }

    public void Update()
    {
        // construction progress
        foreach (var b in Buildings)
        {
            if (!b.IsConstructed && b.RemainingBuildTime > 0f)
            {
                b.RemainingBuildTime -= tickDelta;
                if (b.RemainingBuildTime <= 0f)
                {
                    b.RemainingBuildTime = 0f;
                    b.IsConstructed = true;
                }
            }
        }

        // process training: try to place new unit into a constructed ArmyCamp with space
        if (TrainingQueue.Count > 0)
        {
            // find a constructed camp with available space
            Building chosenCamp = null;
            foreach (var b in Buildings)
            {
                if (b.IsConstructed && b.Type == "ArmyCamp" && b.HasSpace())
                {
                    chosenCamp = b;
                    break;
                }
            }

            if (chosenCamp != null)
            {
                var next = TrainingQueue.Dequeue();
                var troop = new Troop { X = chosenCamp.X, Y = chosenCamp.Y, Type = next, IsGarrisoned = true };
                Troops.Add(troop);
                chosenCamp.Occupied++;
            }
            // if no camp has space, keep troops in queue
        }

        // simple troop behavior: wander a bit (only for non-garrisoned troops)
        foreach (var t in Troops)
        {
            if (t.IsGarrisoned) continue;
            if (rand.NextDouble() < 0.3)
            {
                t.X = Math.Max(0, Math.Min(Width-1, t.X + rand.Next(-1,2)));
                t.Y = Math.Max(0, Math.Min(Height-1, t.Y + rand.Next(-1,2)));
            }
        }
    }

    public void Draw(Graphics g, Size clientSize)
    {
        // draw sky/background first so transparent areas show sky behind everything
        var origCompositing = g.CompositingMode;
        try
        {
            g.CompositingMode = CompositingMode.SourceOver;
            if (skyImage != null)
            {
                g.DrawImage(skyImage, new RectangleF(0, 0, clientSize.Width, clientSize.Height));
            }
            if (backgroundImage != null)
            {
                g.DrawImage(backgroundImage, new RectangleF(0, 0, clientSize.Width, clientSize.Height));
            }
        }
        finally
        {
            g.CompositingMode = origCompositing;
        }

        // draw tiles using camera/zoom-aware conversion
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var p = IsoToScreenF(x, y, clientSize);
            float tileWz = tileW * Zoom;
            float tileHz = tileH * Zoom;
                if (grassImage != null)
                {
                    var dest = new RectangleF(p.X, p.Y, tileWz, tileHz);
                    g.DrawImage(grassImage, dest);
                }
                else
                {
                    var poly = new PointF[] {
                        new PointF(p.X, p.Y + tileHz/2f),
                        new PointF(p.X + (tileWz/2f), p.Y),
                        new PointF(p.X + tileWz, p.Y + (tileHz/2f)),
                        new PointF(p.X + (tileWz/2f), p.Y + tileHz)
                    };
                    g.FillPolygon(Brushes.LightGreen, poly);
                    g.DrawPolygon(Pens.DarkGreen, poly);
                }
        }

        // draw buildings
        foreach (var b in Buildings)
        {
            var p = IsoToScreenF(b.X, b.Y, clientSize);
            DrawBuilding(g, b, p);
        }

        // draw troops
        foreach (var t in Troops)
        {
            var p = IsoToScreenF(t.X, t.Y, clientSize);
            DrawTroop(g, t, p);
        }
    }

    private void DrawBuilding(Graphics g, Building b, PointF p)
    {
        float tileWz = tileW * Zoom;
        float tileHz = tileH * Zoom;
        var rectF = new RectangleF(p.X, p.Y - tileHz, tileWz, tileHz*2f);
        // try to load sprite from Assets/[type].png
        var path = Path.Combine("Assets", b.Type + ".png");
        if (File.Exists(path))
        {
            try { using var img = Image.FromFile(path); g.DrawImage(img, rectF); }
            catch { g.FillRectangle(Brushes.Brown, Rectangle.Truncate(rectF)); }
        }
        else
        {
            g.FillRectangle(Brushes.Brown, Rectangle.Truncate(rectF));
            g.DrawString(b.Type, SystemFonts.DefaultFont, Brushes.White, Rectangle.Truncate(rectF).Location);

            // if under construction, draw progress bar
            if (!b.IsConstructed && b.BuildTimeSeconds > 0f)
            {
                float progress = 1f - (b.RemainingBuildTime / b.BuildTimeSeconds);
                var barRect = new RectangleF(rectF.X, rectF.Bottom + 2f, rectF.Width, 6f);
                g.FillRectangle(Brushes.DarkGray, Rectangle.Truncate(barRect));
                var innerRect = new RectangleF(barRect.X, barRect.Y, barRect.Width * progress, barRect.Height);
                g.FillRectangle(Brushes.LimeGreen, Rectangle.Truncate(innerRect));
                g.DrawRectangle(Pens.Black, Rectangle.Truncate(barRect));
            }
        }
    }

    private void DrawTroop(Graphics g, Troop t, PointF p)
    {
        float tileWz = tileW * Zoom;
        float tileHz = tileH * Zoom;
        var rectF = new RectangleF(p.X + tileWz/4f, p.Y, tileWz/2f, tileHz);
        var path = Path.Combine("Assets", t.Type + ".png");
        if (File.Exists(path))
        {
            try { using var img = Image.FromFile(path); g.DrawImage(img, rectF); }
            catch { g.FillEllipse(Brushes.Blue, Rectangle.Truncate(rectF)); }
        }
        else
        {
            g.FillEllipse(Brushes.Blue, Rectangle.Truncate(rectF));
            g.DrawString(t.Type[0].ToString(), SystemFonts.DefaultFont, Brushes.White, Rectangle.Truncate(rectF).Location);
        }
    }

    public Point IsoToScreen(int x, int y, Point origin)
    {
        int sx = (x - y) * (tileW/2);
        int sy = (x + y) * (tileH/2);
        return new Point(origin.X + sx - tileW/2, origin.Y + sy - tileH);
    }

    // Convert isometric tile coords to screen (float) taking camera and zoom into account
    private PointF IsoToScreenF(float x, float y, Size clientSize)
    {
        var origin = new PointF(clientSize.Width / 2f + Camera.X, 80f + Camera.Y);
        float tileWz = tileW * Zoom;
        float tileHz = tileH * Zoom;
        float sx = (x - y) * (tileWz / 2f);
        float sy = (x + y) * (tileHz / 2f);
        return new PointF(origin.X + sx - tileWz / 2f, origin.Y + sy - tileHz);
    }

    // Convert screen point to isometric tile coords using camera and zoom
    public PointF ScreenToIso(Point screen, Size clientSize)
    {
        var origin = new PointF(clientSize.Width / 2f + Camera.X, 80f + Camera.Y);
        float tileWz = tileW * Zoom;
        float tileHz = tileH * Zoom;

        float px = screen.X - origin.X + tileWz / 2f;
        float py = screen.Y - origin.Y + tileHz;
        float x = (px / (tileWz / 2f) + py / (tileHz / 2f)) / 2f;
        float y = (py / (tileHz / 2f) - (px / (tileWz / 2f))) / 2f;
        return new PointF((float)Math.Floor(x), (float)Math.Floor(y));
    }

    // Expose helper to get screen position of tile
    public PointF IsoToScreenPublic(float x, float y, Size clientSize) => IsoToScreenF(x, y, clientSize);
}
