using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TurtleIsle {
internal sealed class PondSceneView : SceneView {
    const float CanvasWidth = 520, CanvasHeight = 326;
    const float CenterX = 260, CenterY = 158, UnitX = 75, UnitZ = 60;
    const double DryRockEdge = .845;
    static readonly RectangleF Pool = WorldOval(0, 0, Habitat.PoolRadiusX, Habitat.PoolRadiusZ);
    static readonly RectangleF Rock = WorldOval(Habitat.RockCenterX, Habitat.RockCenterZ,
        Habitat.RockRadiusX * DryRockEdge, Habitat.RockRadiusZ * DryRockEdge);
    Bitmap backdrop;
    bool backdropDesktop;

    internal PondSceneView() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = true;
    }

    float ViewScale { get { return Math.Max(.01f, Math.Min(Width / CanvasWidth, Height / CanvasHeight)); } }

    internal override V3 ToWorld(Point point) {
        float scale = ViewScale;
        float x = (point.X - (Width - CanvasWidth * scale) / 2) / scale;
        float y = (point.Y - (Height - CanvasHeight * scale) / 2) / scale;
        return new V3((x - CenterX) / UnitX, 0, (y - CenterY) / UnitZ);
    }

    internal override Point ToScreen(V3 point) {
        float scale = ViewScale;
        PointF p = Project(point.X, point.Z);
        return Point.Round(new PointF(p.X * scale + (Width - CanvasWidth * scale) / 2,
            p.Y * scale + (Height - CanvasHeight * scale) / 2));
    }

    internal override void Render() { Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) { DrawFrame(e.Graphics); }

    internal override void CapturePng(string file) {
        using (Bitmap bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb)) {
            using (Graphics graphics = Graphics.FromImage(bitmap)) DrawFrame(graphics);
            bitmap.Save(file, ImageFormat.Png);
        }
    }

    void DrawFrame(Graphics graphics) {
        if (Width < 1 || Height < 1) return;
        if (backdrop == null || backdrop.Size != ClientSize || backdropDesktop != Desktop) RebuildBackdrop();
        graphics.DrawImageUnscaled(backdrop, 0, 0);
        GraphicsState frame = graphics.Save();
        SetupCanvas(graphics);
        DrawRipples(graphics);
        double heading = Math.Atan2(Math.Cos(Brain.Heading) * UnitZ, Math.Sin(Brain.Heading) * UnitX);
        using (GraphicsPath boundary = new GraphicsPath()) {
            boundary.AddEllipse(RectangleF.Inflate(Pool, -2, -2));
            graphics.SetClip(boundary, CombineMode.Intersect);
            foreach (Pellet food in Brain.Food) {
                PointF p = Project(food.Position.X, food.Position.Z);
                float bob = (float)Math.Sin(food.Age * 4) * 1.1f;
                FillOval(graphics, Color.FromArgb(90, 52, 72, 57), p.X - 4, p.Y - 2, 8, 6);
                FillOval(graphics, Color.FromArgb(112, 67, 42), p.X - 3.8f, p.Y - 4 + bob, 7.6f, 6);
                FillOval(graphics, Color.FromArgb(217, 158, 96), p.X - 2.2f, p.Y - 3.5f + bob, 3, 2);
            }
            PondTurtle.Draw(graphics, Brain, Project(Brain.Position.X, Brain.Position.Z), (float)(heading * 180 / Math.PI));
        }
        graphics.Restore(frame);
    }

    void SetupCanvas(Graphics graphics) {
        float scale = ViewScale;
        graphics.TranslateTransform((Width - CanvasWidth * scale) / 2, (Height - CanvasHeight * scale) / 2);
        graphics.ScaleTransform(scale, scale);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
    }

    void RebuildBackdrop() {
        if (backdrop != null) backdrop.Dispose();
        backdrop = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        backdropDesktop = Desktop;
        using (Graphics graphics = Graphics.FromImage(backdrop)) {
            graphics.Clear(Desktop ? Color.Magenta : Color.FromArgb(242, 241, 231));
            SetupCanvas(graphics);
            RectangleF baseOval = Pool;
            baseOval.Offset(0, 9);
            if (!Desktop) {
                for (int i = 5; i >= 1; i--) {
                    RectangleF shadow = RectangleF.Inflate(baseOval, i * 2, i * 1.5f);
                    shadow.Offset(0, 4);
                    FillOval(graphics, Color.FromArgb(9, 39, 72, 60), shadow);
                }
            }
            // Keep partially blended pixels away from the WinForms transparency key.
            if (Desktop) graphics.SmoothingMode = SmoothingMode.None;
            FillOval(graphics, Color.FromArgb(40, 85, 72), baseOval);
            FillOval(graphics, Color.FromArgb(66, 117, 98), Pool);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            GradientOval(graphics, RectangleF.Inflate(Pool, -2, -2), Color.FromArgb(193, 215, 155),
                Color.FromArgb(105, 156, 124), 70);
            GradientOval(graphics, RectangleF.Inflate(Pool, -7, -7), Color.FromArgb(160, 207, 180),
                Color.FromArgb(70, 148, 143), 72);
            DrawWaterDetails(graphics);
            DrawRock(graphics);
        }
    }

    static void DrawWaterDetails(Graphics graphics) {
        GraphicsState state = graphics.Save();
        using (GraphicsPath boundary = new GraphicsPath()) {
            boundary.AddEllipse(RectangleF.Inflate(Pool, -7, -7));
            graphics.SetClip(boundary, CombineMode.Intersect);
        }
        Random random = new Random(23);
        for (int i = 0; i < 110; i++) {
            double x = random.NextDouble() * 6 - 3, z = random.NextDouble() * 4.4 - 2.2;
            if (!Habitat.InPool(new V3(x, 0, z), .93) || Habitat.StoneHeight(x, z) > .02) continue;
            PointF p = Project(x, z);
            float size = 2 + (float)random.NextDouble() * 12;
            FillOval(graphics, Color.FromArgb(40, 33, 87, 74), p.X, p.Y + 1, size, size * .55f);
            FillOval(graphics, Color.FromArgb(random.Next(35, 110), 205, 207, 162),
                p.X, p.Y, size - 1, size * .49f);
        }
        using (Pen light = new Pen(Color.FromArgb(105, 226, 246, 210), 1.6f)) {
            light.StartCap = light.EndCap = LineCap.Round;
            graphics.DrawArc(light, RectangleF.Inflate(Pool, -13, -12), 209, 65);
            graphics.DrawArc(light, RectangleF.Inflate(Pool, -15, -14), 349, 52);
            graphics.DrawBezier(light, 325, 97, 346, 90, 360, 92, 378, 90);
            graphics.DrawBezier(light, 137, 236, 152, 232, 168, 234, 185, 229);
            graphics.DrawBezier(light, 306, 260, 322, 255, 337, 256, 352, 250);
        }
        graphics.Restore(state);
    }

    static void DrawRock(Graphics graphics) {
        RectangleF shadow = RectangleF.Inflate(Rock, 9, 6);
        shadow.Offset(5, 5);
        FillOval(graphics, Color.FromArgb(65, 45, 83, 65), shadow);
        RectangleF slope = RectangleF.Inflate(Rock, 3, 2);
        slope.Offset(0, 4);
        GradientOval(graphics, slope, Color.FromArgb(157, 153, 110), Color.FromArgb(92, 106, 79), 80);
        GradientOval(graphics, Rock, Color.FromArgb(227, 214, 163), Color.FromArgb(156, 155, 108), 72);
        using (Pen highlight = new Pen(Color.FromArgb(182, 243, 232, 184), 2)) {
            highlight.StartCap = highlight.EndCap = LineCap.Round;
            graphics.DrawArc(highlight, RectangleF.Inflate(Rock, -5, -5), 197, 100);
        }
        using (Pen layers = new Pen(Color.FromArgb(66, 92, 101, 65), 1.4f)) {
            layers.StartCap = layers.EndCap = LineCap.Round;
            graphics.DrawBezier(layers, 127, 147, 172, 175, 243, 173, 287, 148);
            graphics.DrawBezier(layers, 175, 100, 203, 111, 217, 102, 250, 107);
            graphics.DrawBezier(layers, 139, 126, 152, 130, 154, 139, 166, 141);
        }
        Random random = new Random(7);
        for (int i = 0; i < 38; i++) {
            float x = (float)(random.NextDouble() * 1.8 - .9);
            float y = (float)(random.NextDouble() * 1.8 - .9);
            if (x * x + y * y > .86f) continue;
            float size = 1 + (float)random.NextDouble() * 3;
            FillOval(graphics, Color.FromArgb(32, 82, 88, 56), Rock.X + Rock.Width * (.5f + x * .5f),
                Rock.Y + Rock.Height * (.5f + y * .5f), size, size * .55f);
        }
    }

    void DrawRipples(Graphics graphics) {
        if (Brain.Ripples.Count == 0) return;
        GraphicsState state = graphics.Save();
        using (GraphicsPath water = new GraphicsPath())
        using (GraphicsPath rock = new GraphicsPath()) {
            water.AddEllipse(RectangleF.Inflate(Pool, -8, -8));
            rock.AddEllipse(Rock);
            graphics.SetClip(water, CombineMode.Intersect);
            using (Region dryRock = new Region(rock)) graphics.ExcludeClip(dryRock);
            foreach (Ripple ripple in Brain.Ripples) {
                PointF p = Project(ripple.Position.X, ripple.Position.Z);
                float width = 16 + (float)ripple.Age * 61;
                float height = width * UnitZ / UnitX;
                int opacity = (int)(145 * Math.Max(0, 1 - ripple.Age / 2.5));
                using (Pen ring = new Pen(Color.FromArgb(opacity, 222, 244, 218), 1.7f))
                    graphics.DrawEllipse(ring, p.X - width / 2, p.Y - height / 2, width, height);
            }
        }
        graphics.Restore(state);
    }

    static PointF Project(double x, double z) {
        return new PointF(CenterX + (float)x * UnitX, CenterY + (float)z * UnitZ);
    }

    static RectangleF WorldOval(double cx, double cz, double rx, double rz) {
        PointF corner = Project(cx - rx, cz - rz);
        return new RectangleF(corner.X, corner.Y, (float)(2 * rx * UnitX), (float)(2 * rz * UnitZ));
    }

    internal static void FillOval(Graphics graphics, Color color, float x, float y, float width, float height) {
        FillOval(graphics, color, new RectangleF(x, y, width, height));
    }

    static void FillOval(Graphics graphics, Color color, RectangleF bounds) {
        using (SolidBrush brush = new SolidBrush(color)) graphics.FillEllipse(brush, bounds);
    }

    internal static void GradientOval(Graphics graphics, RectangleF bounds, Color light, Color dark, float angle) {
        using (LinearGradientBrush brush = new LinearGradientBrush(bounds, light, dark, angle))
            graphics.FillEllipse(brush, bounds);
    }

    protected override void Dispose(bool disposing) {
        if (disposing && backdrop != null) backdrop.Dispose();
        base.Dispose(disposing);
    }
}
}
