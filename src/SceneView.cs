using System;
using System.Drawing;
using System.Windows.Forms;

namespace TurtleIsle {
internal abstract class SceneView : Control {
    internal readonly Brain Brain = new Brain();
    internal bool Desktop;
    internal event Action StateChanged;
    internal event Action<Point> ContextRequested;
    Point previousPointer;
    DateTime lastPointer = DateTime.UtcNow;

    internal abstract V3 ToWorld(Point point);
    internal abstract Point ToScreen(V3 point);
    internal abstract void Render();
    internal abstract void CapturePng(string file);

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        V3 point = ToWorld(e.Location);
        DateTime now = DateTime.UtcNow;
        double elapsed = Math.Max(.016, (now - lastPointer).TotalSeconds);
        Brain.PointerAt(point, Habitat.InPool(point), (point - ToWorld(previousPointer)).Length / elapsed);
        Cursor = Brain.Feeding ? Cursors.Cross : Cursors.Default;
        previousPointer = e.Location;
        lastPointer = now;
    }

    protected override void OnMouseLeave(EventArgs e) {
        base.OnMouseLeave(e);
        Brain.PointerAt(Brain.Pointer, false, 0);
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left) return;
        V3 point = ToWorld(e.Location);
        if (Brain.Feeding) Brain.Feed(point);
        else if ((point - Brain.Position).Length < .9) Brain.Startle();
        if (StateChanged != null) StateChanged();
    }

    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right && ContextRequested != null) ContextRequested(e.Location);
    }
}
}
