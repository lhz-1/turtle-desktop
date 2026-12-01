using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TurtleIsle {
internal static class PondTurtle {
    static readonly Color SkinLight = Color.FromArgb(143, 154, 90);
    static readonly Color SkinDark = Color.FromArgb(61, 79, 55);
    static readonly Color Stripe = Color.FromArgb(211, 205, 131);
    static readonly Color ShellDark = Color.FromArgb(67, 55, 40);

    internal static void Draw(Graphics graphics, Brain brain, PointF position, float heading) {
        GraphicsState pose = graphics.Save();
        graphics.TranslateTransform(position.X, position.Y);
        graphics.RotateTransform(heading);
        float head = (float)brain.Extension;
        float movement = (float)brain.Motion * (.28f + .72f * head);
        float phase = (float)brain.WalkPhase;
        float breath = (float)Math.Sin(brain.Time * 1.8);
        PondSceneView.FillOval(graphics, Color.FromArgb(63, 38, 66, 49), -38, -23, 92, 53);

        DrawTail(graphics, head);
        for (int side = -1; side <= 1; side += 2) {
            float swing = (float)Math.Sin(phase + (side == 1 ? Math.PI : 0)) * movement;
            float rearSwing = (float)Math.Sin(phase + (side == 1 ? 0 : Math.PI)) * movement;
            float push = (float)brain.TurnEffort * side * movement * 13;
            DrawFoot(graphics, 20, side, 20 + 29 * swing + push, head);
            DrawFoot(graphics, -22, side, -32 + 22 * rearSwing + push, head);
        }

        DrawHead(graphics, head, (float)brain.HeadTurn, (float)brain.Mouth, breath);
        DrawShell(graphics, breath);
        graphics.Restore(pose);
    }

    static void DrawTail(Graphics graphics, float extension) {
        if (extension < .3f) return;
        using (GraphicsPath tail = new GraphicsPath()) {
            tail.AddBezier(-26, -4, -35, -5, -43, -4, -47 - extension * 5, 3);
            tail.AddBezier(-47 - extension * 5, 3, -42, 1, -35, 5, -26, 5);
            tail.CloseFigure();
            using (SolidBrush brush = new SolidBrush(SkinDark)) graphics.FillPath(brush, tail);
        }
    }

    static void DrawFoot(Graphics graphics, float x, int side, float angle, float extension) {
        GraphicsState foot = graphics.Save();
        graphics.TranslateTransform(x, side * (12 + extension * 4));
        graphics.ScaleTransform(1, side);
        graphics.RotateTransform(angle);
        float length = 10 + extension * 12;
        using (GraphicsPath silhouette = new GraphicsPath()) {
            silhouette.AddBezier(-7, 0, -10, length * .51f, -7, length, 1, length);
            silhouette.AddBezier(1, length, 7, length, 10, length * .66f, 6, 0);
            silhouette.CloseFigure();
            using (LinearGradientBrush skin = new LinearGradientBrush(silhouette.GetBounds(), SkinLight, SkinDark, 90))
                graphics.FillPath(skin, silhouette);
            using (Pen line = new Pen(SkinDark, 1.1f)) graphics.DrawPath(line, silhouette);
        }
        using (Pen stripe = new Pen(Color.FromArgb(170, Stripe), 1)) {
            graphics.DrawBezier(stripe, -4, 6, -5, 8, -3, length - 5, -2, length - 4);
            graphics.DrawBezier(stripe, 2, 6, 4, 9, 3, length - 6, 3, length - 5);
        }
        graphics.Restore(foot);
    }

    static void DrawHead(Graphics graphics, float extension, float turn, float mouth, float breath) {
        GraphicsState neck = graphics.Save();
        graphics.TranslateTransform(28, 0);
        graphics.RotateTransform(turn * 37);
        float headX = -9 + extension * 30 + breath * .65f;
        PondSceneView.GradientOval(graphics, new RectangleF(-12, -7, Math.Max(16, headX + 18), 14),
            SkinLight, SkinDark, 82);
        PondSceneView.GradientOval(graphics, new RectangleF(headX - 8, -10, 23, 20),
            SkinLight, SkinDark, 78);
        using (Pen stripe = new Pen(Stripe, 1.4f)) {
            stripe.StartCap = stripe.EndCap = LineCap.Round;
            graphics.DrawBezier(stripe, headX - 10, -5, headX - 1, -6, headX + 3, -8, headX + 7, -6);
            graphics.DrawBezier(stripe, headX - 10, 5, headX - 1, 6, headX + 3, 8, headX + 7, 6);
        }
        Color eye = Color.FromArgb(36, 48, 37);
        PondSceneView.FillOval(graphics, eye, headX + 5, -7.8f, 4, 3.6f);
        PondSceneView.FillOval(graphics, eye, headX + 5, 4.2f, 4, 3.6f);
        PondSceneView.FillOval(graphics, Color.FromArgb(243, 231, 190), headX + 6.8f, -7.2f, 1.1f, 1.1f);
        PondSceneView.FillOval(graphics, Color.FromArgb(243, 231, 190), headX + 6.8f, 4.8f, 1.1f, 1.1f);
        if (mouth > .12f) PondSceneView.FillOval(graphics, eye, headX + 10, -3.1f, 5.7f + mouth * 3, 6.2f);
        graphics.Restore(neck);
    }

    static void DrawShell(Graphics graphics, float breath) {
        float depth = 26 + breath * .45f;
        RectangleF shell = new RectangleF(-36, -depth, 72, depth * 2);
        PondSceneView.FillOval(graphics, ShellDark, -37, -depth - 1.1f, 74, depth * 2 + 2.2f);
        PondSceneView.GradientOval(graphics, shell, Color.FromArgb(172, 125, 75), Color.FromArgb(96, 67, 48), 58);
        PondSceneView.GradientOval(graphics, RectangleF.Inflate(shell, -4, -4), Color.FromArgb(161, 110, 66),
            Color.FromArgb(99, 64, 46), 76);
        using (Pen seam = new Pen(Color.FromArgb(198, 225, 181, 117), 1.15f))
        using (Pen rim = new Pen(Color.FromArgb(150, 224, 177, 115), 1)) {
            RectangleF inner = RectangleF.Inflate(shell, -4.6f, -4);
            graphics.DrawEllipse(rim, inner);
            for (int side = -1; side <= 1; side += 2) {
                graphics.DrawLines(seam, new PointF[] {
                    new PointF(-33, side * 2), new PointF(-20, side * 9), new PointF(-10, side * 13),
                    new PointF(4, side * 12), new PointF(17, side * 11), new PointF(30, side * 6)
                });
                graphics.DrawLine(seam, -20, side * 9, -21, side * 17);
                graphics.DrawLine(seam, -6, side * 13, -8, side * 21);
                graphics.DrawLine(seam, 12, side * 11, 15, side * 20);
                graphics.DrawArc(rim, RectangleF.Inflate(shell, -7, -6), side == 1 ? 21 : 222, 45);
            }
            graphics.DrawLine(seam, -20, -9, -20, 9);
            graphics.DrawLine(seam, -4, -12, -4, 12);
            graphics.DrawLine(seam, 14, -11, 14, 11);
        }
        using (Pen ridge = new Pen(Color.FromArgb(130, 233, 173, 106), 1.7f)) {
            ridge.StartCap = ridge.EndCap = LineCap.Round;
            graphics.DrawBezier(ridge, -29, 2, -14, -2, 9, -3, 27, -1);
        }
    }
}
}
