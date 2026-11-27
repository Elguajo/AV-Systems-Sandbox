using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AvSandbox.Controls;

/// <summary>Camera-only transform shared by all diagram objects and cable endpoints.</summary>
public sealed class DiagramViewport : Border
{
    public Canvas Scene { get; }
    public double Zoom { get; private set; } = 1;
    public Vector Offset { get; private set; }
    public bool IsPanning => panPointer != null;
    public event Action? CameraChanged;
    private IPointer? panPointer;
    private Point lastPan;
    private Vector panStart;
    private bool spaceHeld;
    private MouseButton panButton;
    private bool handTool;
    private bool quietFocus;
    private bool spacePanned;
    private Button? spaceTarget;
    private Cursor? toolCursor;
    private readonly Control grid;
    /// <summary>Hand tool: a plain left drag pans, like holding Space.</summary>
    public bool HandTool { get => handTool; set { handTool = value; UpdateCursor(); } }
    /// <summary>Resting cursor of the active canvas tool; navigation cursors take precedence.</summary>
    public Cursor? ToolCursor { get => toolCursor; set { toolCursor = value; UpdateCursor(); } }
    /// <summary>Scene rectangle that "fit" should show; defaults to the scene canvas size.</summary>
    public Func<Rect>? ContentBounds { get; set; }
    /// <summary>Bottom strip covered by floating controls; fit keeps content above it.</summary>
    public double BottomInset { get; set; }
    /// <summary>Top strip covered by floating controls; fit and centering keep content below it.</summary>
    public double TopInset { get; set; }
    /// <summary>Height of the canvas area not covered by floating controls.</summary>
    private double VisibleHeight => Math.Max(64, Bounds.Height - BottomInset - TopInset);

    public DiagramViewport(Canvas scene)
    {
        Scene = scene; ClipToBounds = true; Background = Brushes.Transparent;
        grid = new DotGrid(this) { IsHitTestVisible = false };
        var layers = new Grid(); layers.Children.Add(grid); layers.Children.Add(scene); Child = layers;
        Focusable = true; AutomationProperties.SetName(this, "Холст схемы: колесо — масштаб; Space и перетаскивание или средняя кнопка — перемещение");
        scene.HorizontalAlignment = HorizontalAlignment.Left; scene.VerticalAlignment = VerticalAlignment.Top;
        scene.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
        AddHandler(PointerWheelChangedEvent, (_, e) =>
        {
            // A non-finite delta from a driver would make the offset NaN or the zoom factor invalid.
            if (IsPanning || !double.IsFinite(e.Delta.X) || !double.IsFinite(e.Delta.Y)) { e.Handled = true; return; }
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                PanBy(new Vector((e.Delta.Y + e.Delta.X) * 48, 0)); e.Handled = true; return;
            }
            if (e.Delta.Y == 0) { PanBy(new Vector(e.Delta.X * 48, 0)); e.Handled = true; return; }
            // Clamp the exponent: 1.12^huge overflows to infinity and ZoomAt rejects it; the zoom range is clamped anyway.
            ZoomAt(e.GetPosition(this), Math.Pow(1.12, Math.Clamp(e.Delta.Y, -20, 20))); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (IsPanning) { e.Handled = true; return; }
            var properties = e.GetCurrentPoint(this).Properties;
            if (!IsPanPress(properties))
            {
                if (ReferenceEquals(e.Source, this) || ReferenceEquals(e.Source, Scene)) Focus();
                return;
            }
            if (spaceHeld) spacePanned = true;
            panButton = properties.IsMiddleButtonPressed ? MouseButton.Middle : MouseButton.Left;
            panPointer = e.Pointer; lastPan = e.GetPosition(this); panStart = Offset;
            e.Pointer.Capture(this); Cursor = new Cursor(StandardCursorType.SizeAll); Focus(); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (panPointer != e.Pointer) return;
            var point = e.GetPosition(this); PanBy(point - lastPan); lastPan = point; e.Handled = true;
        }, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (panPointer != e.Pointer || e.InitialPressMouseButton != panButton) return;
            EndPan(); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        PointerCaptureLost += (_, _) => { panPointer = null; UpdateCursor(); };
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape && (IsPanning || spaceHeld)) { CancelNavigation(); e.Handled = true; return; }
            if (e.Source is TextBox || (e.Source as Visual)?.GetVisualAncestors().OfType<TextBox>().Any() == true) return;
            if (e.Key == Key.Space && e.KeyModifiers == KeyModifiers.None)
            {
                // Hold + drag pans; a tap without a pan activates the focused canvas button, like Space on any button.
                if (!spaceHeld) { spaceHeld = true; spacePanned = false; spaceTarget = e.Source as Button; UpdateCursor(); }
                e.Handled = true; return;
            }
            if (IsPanning) return;
            if (e.KeyModifiers == KeyModifiers.Shift && e.Key is Key.D0 or Key.D1)
            {
                if (e.Key == Key.D0) SetZoom(1); else FitScene();
                e.Handled = true; return;
            }
            if (e.Source != this) return; // Never steal text/list navigation shortcuts.
            switch (e.Key)
            {
                case Key.Left: PanBy(new Vector(32, 0)); break;
                case Key.Right: PanBy(new Vector(-32, 0)); break;
                case Key.Up: PanBy(new Vector(0, 32)); break;
                case Key.Down: PanBy(new Vector(0, -32)); break;
                case Key.Add: case Key.OemPlus: ZoomAtCenter(1.12); break;
                case Key.Subtract: case Key.OemMinus: ZoomAtCenter(1 / 1.12); break;
                case Key.Home: FitScene(); break;
                default: return;
            }
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, (_, e) =>
        {
            if (e.Key != Key.Space || !spaceHeld) return;
            var tap = !spacePanned && !IsPanning ? spaceTarget : null;
            spaceHeld = false; spaceTarget = null; UpdateCursor(); e.Handled = true;
            if (tap != null && tap.IsEffectivelyEnabled && tap.IsFocused) tap.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }, RoutingStrategies.Tunnel);
        // Touchpad pinch where the platform reports it as a gesture; Windows may instead send Ctrl+wheel, handled above.
        AddHandler(PointerTouchPadGestureMagnifyEvent, (_, e) =>
        {
            if (IsPanning || !double.IsFinite(e.Delta.X) || e.Delta.X == 0) return;
            ZoomAt(e.GetPosition(this), Math.Clamp(1 + e.Delta.X, .5, 2)); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        LostFocus += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
            if (focused != this && focused?.GetVisualAncestors().Contains(this) != true) CancelNavigation();
        });
        scene.GotFocus += (_, e) =>
        {
            if (quietFocus) return;
            if (e.Source is Control control && control.TranslatePoint(default, this) is { } point &&
                !new Rect(Bounds.Size).Contains(new Rect(point, new Size(control.Bounds.Width * Zoom, control.Bounds.Height * Zoom)))) Reveal(control);
        };
        ApplyCamera();
    }
    public void ZoomAtCenter(double factor) => ZoomAt(new Point(Bounds.Width / 2, Bounds.Height / 2), factor);
    /// <summary>Exact preset scale; a factor round trip would leave floating-point drift.</summary>
    public void SetZoom(double zoom) => ZoomTo(new Point(Bounds.Width / 2, Bounds.Height / 2), zoom);
    public void ZoomAt(Point anchor, double factor)
    {
        if (!double.IsFinite(factor) || factor <= 0) throw new ArgumentOutOfRangeException(nameof(factor));
        ZoomTo(anchor, Zoom * factor);
    }
    private void ZoomTo(Point anchor, double target)
    {
        var zoom = Math.Clamp(target, .35, 2.5);
        var ratio = zoom / Zoom;
        Offset = new Vector(anchor.X - (anchor.X - Offset.X) * ratio, anchor.Y - (anchor.Y - Offset.Y) * ratio);
        Zoom = zoom; ApplyCamera();
    }
    public void PanBy(Vector delta) { Offset += delta; ApplyCamera(); }
    internal bool IsPanPress(PointerPointProperties properties) =>
        properties.IsMiddleButtonPressed || ((spaceHeld || handTool) && properties.IsLeftButtonPressed);
    public void FitScene()
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var content = ContentBounds?.Invoke() ?? new Rect(0, 0, Scene.Width, Scene.Height);
        var height = VisibleHeight;
        Zoom = Math.Clamp(Math.Min((Bounds.Width - 32) / content.Width, (height - 32) / content.Height), .35, 1);
        Offset = new Vector((Bounds.Width - content.Width * Zoom) / 2 - content.X * Zoom, TopInset + (height - content.Height * Zoom) / 2 - content.Y * Zoom); ApplyCamera();
    }
    public void Reveal(Control control)
    {
        if (control.TranslatePoint(default, Scene) is not { } point) return;
        CenterOn(new Rect(point, control.Bounds.Size));
    }
    /// <summary>Centers a scene rectangle at the current zoom; works for objects hidden by filters.</summary>
    public void CenterOn(Rect scene)
    {
        Offset = new Vector(Bounds.Width / 2 - scene.Center.X * Zoom, TopInset + VisibleHeight / 2 - scene.Center.Y * Zoom); ApplyCamera();
    }
    /// <summary>Moves keyboard focus without the automatic keep-in-view camera move.</summary>
    public void FocusQuietly(Control control)
    {
        quietFocus = true;
        try { control.Focus(); }
        finally { quietFocus = false; }
    }
    public void CancelNavigation()
    {
        if (IsPanning) { Offset = panStart; ApplyCamera(); }
        spaceHeld = false; spaceTarget = null; EndPan();
    }
    private void EndPan() { var pointer = panPointer; panPointer = null; pointer?.Capture(null); UpdateCursor(); }
    private void UpdateCursor() => Cursor = IsPanning ? new Cursor(StandardCursorType.SizeAll) : spaceHeld || handTool ? new Cursor(StandardCursorType.Hand) : toolCursor;
    private sealed class DotGrid(DiagramViewport viewport) : Control
    {
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            // Bound work to the viewport; dots are presentation, never objects or snap targets.
            var spacing = 24 * viewport.Zoom;
            while (spacing < 16) spacing *= 2;
            var brush = this.FindResource("DividerBrush") as IBrush;
            var startX = (viewport.Offset.X % spacing + spacing) % spacing;
            var startY = (viewport.Offset.Y % spacing + spacing) % spacing;
            for (var x = startX; x < Bounds.Width; x += spacing)
                for (var y = startY; y < Bounds.Height; y += spacing)
                    context.DrawEllipse(brush, null, new Point(x, y), .75, .75);
        }
    }
    private void ApplyCamera()
    {
        Scene.RenderTransform = new MatrixTransform(new Matrix(Zoom, 0, 0, Zoom, Offset.X, Offset.Y));
        grid.InvalidateVisual();
        CameraChanged?.Invoke();
    }
}
