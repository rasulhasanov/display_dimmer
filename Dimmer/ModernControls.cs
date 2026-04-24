using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Dimmer;

internal sealed class ModernButton : Button
{
    [DefaultValue("")]
    public string IconGlyph { get; set; } = "";

    [DefaultValue(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Accent { get; set; }

    public ModernButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.BodyFont;
        ForeColor = Theme.Text;
        BackColor = Theme.SurfaceLight;
        Cursor = Cursors.Hand;
        Height = 38;
        Padding = new Padding(10, 0, 10, 0);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.Rounded(bounds, 8);
        using var fill = new SolidBrush(Accent ? Theme.Accent : BackColor);
        using var textBrush = new SolidBrush(Accent ? Color.FromArgb(8, 18, 25) : ForeColor);

        pevent.Graphics.FillPath(fill, path);

        var iconWidth = string.IsNullOrWhiteSpace(IconGlyph) ? 0 : 24;
        if (iconWidth > 0)
        {
            TextRenderer.DrawText(pevent.Graphics, IconGlyph, Theme.IconFont,
                new Rectangle(12, 0, iconWidth, Height), textBrush.Color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        }

        TextRenderer.DrawText(pevent.Graphics, Text, Font,
            new Rectangle(12 + iconWidth, 0, Width - 24 - iconWidth, Height), textBrush.Color,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

internal sealed class ToggleSwitch : Control
{
    private bool _checked;

    public event EventHandler? CheckedChanged;

    [DefaultValue(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch()
    {
        Size = new Size(50, 28);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var track = Theme.Rounded(new Rectangle(0, 2, Width - 1, Height - 5), Height / 2);
        using var trackBrush = new SolidBrush(Checked ? Theme.Accent2 : Theme.SurfaceLight);
        e.Graphics.FillPath(trackBrush, track);

        var knobSize = Height - 10;
        var knobX = Checked ? Width - knobSize - 6 : 5;
        using var knobBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(knobBrush, knobX, 5, knobSize, knobSize);
    }
}

internal sealed class DimmerSlider : Control
{
    private int _value;
    private bool _dragging;

    public event EventHandler? ValueChanged;

    [DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            value = Math.Clamp(value, 0, 95);
            if (_value == value)
            {
                return;
            }

            _value = value;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public DimmerSlider()
    {
        Height = 34;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _dragging = true;
        Capture = true;
        SetFromX(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            SetFromX(e.X);
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        Capture = false;
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var track = GetTrackBounds();
        var fillWidth = (int)Math.Round(track.Width * (Value / 95.0));
        var fill = new Rectangle(track.X, track.Y, fillWidth, track.Height);

        using var trackPath = Theme.Rounded(track, 5);
        using var trackBrush = new SolidBrush(Theme.SurfaceLight);
        e.Graphics.FillPath(trackBrush, trackPath);

        if (fill.Width > 0)
        {
            using var fillPath = Theme.Rounded(fill, 5);
            using var fillBrush = new SolidBrush(Value > 65 ? Theme.Warning : Theme.Accent);
            e.Graphics.FillPath(fillBrush, fillPath);
        }

        var thumbX = track.X + fillWidth;
        using var thumbBrush = new SolidBrush(Color.White);
        using var borderBrush = new SolidBrush(Color.FromArgb(24, 28, 33));
        e.Graphics.FillEllipse(borderBrush, thumbX - 10, track.Y - 6, 20, 20);
        e.Graphics.FillEllipse(thumbBrush, thumbX - 7, track.Y - 3, 14, 14);
    }

    private Rectangle GetTrackBounds() => new(10, Height / 2 - 4, Width - 20, 8);

    private void SetFromX(int x)
    {
        var track = GetTrackBounds();
        var ratio = Math.Clamp((x - track.X) / (double)track.Width, 0, 1);
        Value = (int)Math.Round(ratio * 95);
    }
}
