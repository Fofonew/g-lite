using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;

// The mouse pictures' shapes, one class each: the outline, the buttons, the wheel and where the light is. MousePicture draws the light
// in its colour, its glow and the text. Points are across (0 left, 1 right) and down (0 front, 1 rear) the body's box.
abstract class MouseShape
{
    // Width over length.
    public abstract float Aspect { get; }
    // The light's centre, and its radius as a share of the width.
    public abstract PointF LightAt { get; }
    public abstract float LightRadius { get; }
    // How far the glow reaches, in radiuses.
    public virtual float GlowReach { get { return 2.4f; } }
    // The light's colour while it's off.
    public virtual Color Unlit { get { return Theme.Border; } }

    public abstract GraphicsPath Outline(RectangleF box);
    public abstract void Draw(Graphics graphics, RectangleF body);

    // The light in its colour: G-Lite's logo on most.
    public virtual void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        Logo.Paint(graphics, light, fill, Theme.KeyOff);
    }

    public static MouseShape For(string name)
    {
        string upper = name.ToUpperInvariant();
        if (upper.Contains("G502 X")) return new G502XShape();
        if (upper.Contains("G705")) return new G705Shape();
        if (upper.Contains("G502")) return new G502Shape();
        if (upper.Contains("G305") || upper.Contains("G304")) return new G305Shape();
        if (upper.Contains("G203") || upper.Contains("G102")) return new G203Shape();
        if (upper.Contains("G604")) return new G604Shape();
        if (Regex.IsMatch(upper, @"\bG9X?\b")) return new G9xShape();
        if (Regex.IsMatch(upper, @"\bDEX\b")) return new DexShape();
        if (Regex.IsMatch(upper, @"\bPRO\b")) return new ProShape();
        return new PlainShape();
    }

    protected static float Scale { get { return Ui.DpiScale; } }

    protected static Func<float, float, PointF> Points(RectangleF box)
    {
        return (across, down) => new PointF(box.X + box.Width * across, box.Y + box.Height * down);
    }

    // The body filled, the lines drawn inside it (clipped to it), then its edge.
    protected void Body(Graphics graphics, RectangleF body, Action<Pen> lines)
    {
        using (var path = Outline(body))
        {
            using (var brush = new SolidBrush(Theme.KeyOff)) graphics.FillPath(brush, path);
            graphics.SetClip(path);
            using (var pen = new Pen(Theme.PictureBackground, 1.5f * Scale) { LineJoin = LineJoin.Round }) lines(pen);
            graphics.ResetClip();
            using (var pen = new Pen(Theme.Border)) graphics.DrawPath(pen, path);
        }
    }

    // A wheel in its slot, ridged.
    protected static void Wheel(Graphics graphics, RectangleF wheel, float radius)
    {
        Ui.Fill(graphics, wheel, radius, Theme.Border, Theme.Border);
        using (var pen = new Pen(Theme.PictureBackground, 1 * Scale))
            for (int ridge = 1; ridge < 8; ridge++)
                graphics.DrawLine(pen, wheel.X + 1 * Scale, wheel.Y + wheel.Height * ridge / 8, wheel.Right - 1 * Scale, wheel.Y + wheel.Height * ridge / 8);
    }
}

// A mouse without its own shape: rounded, the buttons split down the middle, a slot for the wheel, a round light on the palm.
class PlainShape : MouseShape
{
    public override float Aspect { get { return 0.6f; } }
    public override PointF LightAt { get { return new PointF(0.5f, 0.68f); } }
    public override float LightRadius { get { return 0.17f; } }
    public override Color Unlit { get { return Theme.PictureBackground; } }

    public override GraphicsPath Outline(RectangleF box) { return Ui.Round(box, box.Width / 2); }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        float split = body.Y + body.Height * 0.4f;
        Body(graphics, body, pen =>
        {
            graphics.DrawLine(pen, body.X + body.Width / 2, body.Y, body.X + body.Width / 2, split);
            graphics.DrawLine(pen, body.X, split, body.Right, split);
        });
        Ui.Fill(graphics, new RectangleF(body.X + body.Width / 2 - 4 * Scale, body.Y + body.Height * 0.12f, 8 * Scale, body.Height * 0.17f),
            4 * Scale, Theme.PictureBackground, Theme.PictureBackground);
    }

    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        using (var brush = new SolidBrush(fill)) graphics.FillEllipse(brush, light);
    }
}

// The PRO family (the G Pro Wireless, the PRO X SUPERLIGHTs), from a photo: a dome at each end, nearly straight sides, the buttons in
// grooves set in from the sides with rounded rear corners, the wheel in its slot, side buttons on both sides, the DPI dots and the
// light on the palm.
class ProShape : MouseShape
{
    public override float Aspect { get { return 0.5f; } }
    public override PointF LightAt { get { return new PointF(0.5f, 0.75f); } }
    public override float LightRadius { get { return 0.12f; } }

    // Where the buttons end; the grooves' notch near the front and where they run (left and right, at the notch and at the end).
    protected virtual float Split { get { return 0.45f; } }
    protected virtual float Notch { get { return 0.1f; } }
    protected virtual float[] Grooves { get { return new[] { 0.07f, 0.1f, 0.93f, 0.9f }; } }
    protected virtual RectangleF Slot { get { return new RectangleF(0.415f, 0.11f, 0.17f, 0.17f); } }

    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddBezier(at(0.5f, 0), at(0.79f, 0), at(0.98f, 0.07f), at(0.985f, 0.22f));
        path.AddLine(at(0.985f, 0.22f), at(1, 0.7f));
        path.AddBezier(at(1, 0.7f), at(1, 0.92f), at(0.78f, 1), at(0.5f, 1));
        path.AddBezier(at(0.5f, 1), at(0.22f, 1), at(0, 0.92f), at(0, 0.7f));
        path.AddLine(at(0, 0.7f), at(0.015f, 0.22f));
        path.AddBezier(at(0.015f, 0.22f), at(0.02f, 0.07f), at(0.21f, 0), at(0.5f, 0));
        path.CloseFigure();
        return path;
    }

    // Both sides: the PRO family is ambidextrous.
    protected virtual void SideButtons(Graphics graphics, RectangleF body)
    {
        foreach (var side in new[] { 0f, 1f })
            foreach (var buttonTop in new[] { 0.44f, 0.53f })
                Ui.Fill(graphics, new RectangleF(body.X + side * body.Width - 2.5f * Scale, body.Y + body.Height * buttonTop, 5 * Scale,
                    body.Height * 0.085f), 2 * Scale, Theme.KeyOff, Theme.Border);
    }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        float x = body.X, y = body.Y, width = body.Width, height = body.Height;
        SideButtons(graphics, body);
        Body(graphics, body, pen =>
        {
            float bottom = y + height * Split, notch = y + height * Notch;
            graphics.DrawLine(pen, x + width / 2, y, x + width / 2, bottom);
            // The buttons' outer grooves, from the notch near the front to where they end, their rear corners rounded as on the mouse.
            float corner = width * 0.06f, left = x + width * Grooves[1], right = x + width * Grooves[3];
            using (var grooves = new GraphicsPath())
            {
                grooves.AddLine(x, notch, x + width * Grooves[0], notch);
                grooves.AddLine(x + width * Grooves[0], notch, left, bottom - corner);
                grooves.AddBezier(left, bottom - corner, left, bottom - corner * 0.45f, left + corner * 0.45f, bottom, left + corner, bottom);
                grooves.AddLine(left + corner, bottom, right - corner, bottom);
                grooves.AddBezier(right - corner, bottom, right - corner * 0.45f, bottom, right, bottom - corner * 0.45f, right, bottom - corner);
                grooves.AddLine(right, bottom - corner, x + width * Grooves[2], notch);
                grooves.AddLine(x + width * Grooves[2], notch, x + width, notch);
                graphics.DrawPath(pen, grooves);
            }
        });
        var slot = new RectangleF(x + width * Slot.X, y + height * Slot.Y, width * Slot.Width, height * Slot.Height);
        Ui.Fill(graphics, slot, slot.Width * 0.35f, Theme.PictureBackground, Theme.PictureBackground);
        var wheel = new RectangleF(slot.X + slot.Width * 0.25f, slot.Y + slot.Height * 0.08f, slot.Width * 0.5f, slot.Height * 0.84f);
        Wheel(graphics, wheel, wheel.Width / 2);
        DpiDots(graphics, body);
    }

    protected virtual void DpiDots(Graphics graphics, RectangleF body)
    {
        using (var brush = new SolidBrush(Theme.Border))
            for (int dot = 0; dot < 3; dot++)
                graphics.FillEllipse(brush, body.X + body.Width / 2 - 1.5f * Scale, body.Y + body.Height * (0.485f + dot * 0.03f), 3 * Scale, 3 * Scale);
    }
}

// The PRO X 2 DEX, right-handed, from its photo: the PRO's buttons and wheel, narrower at the front than at the rear, a slight waist
// on the left below its two side buttons, no DPI dots.
class DexShape : ProShape
{
    public override float Aspect { get { return 0.54f; } }
    public override PointF LightAt { get { return new PointF(0.5f, 0.74f); } }
    public override float LightRadius { get { return 0.1f; } }
    protected override float Split { get { return 0.46f; } }
    protected override float Notch { get { return 0.12f; } }
    protected override float[] Grooves { get { return new[] { 0.12f, 0.15f, 0.91f, 0.89f }; } }
    protected override RectangleF Slot { get { return new RectangleF(0.43f, 0.135f, 0.15f, 0.165f); } }

    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddBezier(at(0.5f, 0), at(0.78f, 0), at(0.92f, 0.06f), at(0.93f, 0.18f));
        path.AddBezier(at(0.93f, 0.18f), at(0.95f, 0.4f), at(0.99f, 0.55f), at(0.995f, 0.72f));
        path.AddBezier(at(0.995f, 0.72f), at(1, 0.92f), at(0.78f, 1), at(0.5f, 1));
        path.AddBezier(at(0.5f, 1), at(0.2f, 1), at(0, 0.9f), at(0.005f, 0.75f));
        path.AddBezier(at(0.005f, 0.75f), at(0.01f, 0.62f), at(0.07f, 0.58f), at(0.07f, 0.5f));
        path.AddBezier(at(0.07f, 0.5f), at(0.07f, 0.38f), at(0.04f, 0.28f), at(0.05f, 0.2f));
        path.AddBezier(at(0.05f, 0.2f), at(0.06f, 0.06f), at(0.22f, 0), at(0.5f, 0));
        path.CloseFigure();
        return path;
    }

    protected override void SideButtons(Graphics graphics, RectangleF body)
    {
        foreach (var buttonTop in new[] { 0.28f, 0.45f })
            Ui.Fill(graphics, new RectangleF(body.X + body.Width * 0.05f - 2.5f * Scale, body.Y + body.Height * buttonTop, 5 * Scale,
                body.Height * 0.16f), 2 * Scale, Theme.KeyOff, Theme.Border);
    }

    protected override void DpiDots(Graphics graphics, RectangleF body) { }
}

// The G502 family, traced from a schematic of the G502 LIGHTSPEED: the buttons as blades either side of a strip with the wheel, the
// mode button and G9, G7 and G8 on the left, the thumb rest bulging at the left rear, the palm with the logo and the DPI lights, both
// lit in the mouse's colour.
class G502Shape : MouseShape
{
    public override float Aspect { get { return 0.57f; } }
    public override PointF LightAt { get { return new PointF(0.4f, 0.686f); } }
    public override float LightRadius { get { return 0.09f; } }

    // The two button blades at the front with the strip's notch between them, the right side, the rear, and the left side's thumb
    // rest and side buttons back up to the left blade.
    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddLines(new[] { at(0.21f, 0.095f), at(0.477f, 0.018f), at(0.485f, 0.093f), at(0.64f, 0.095f), at(0.621f, 0.002f), at(0.858f, 0.089f) });
        path.AddBezier(at(0.858f, 0.089f), at(0.9f, 0.12f), at(0.95f, 0.2f), at(0.966f, 0.292f));
        path.AddLines(new[] { at(0.966f, 0.292f), at(0.992f, 0.704f), at(0.975f, 0.745f) });
        path.AddBezier(at(0.975f, 0.745f), at(0.96f, 0.9f), at(0.75f, 1), at(0.533f, 1));
        path.AddBezier(at(0.533f, 1), at(0.35f, 1), at(0.18f, 0.85f), at(0.025f, 0.698f));
        path.AddLine(at(0.025f, 0.698f), at(0.005f, 0.67f));
        path.AddBezier(at(0.005f, 0.67f), at(0, 0.55f), at(0.01f, 0.47f), at(0.08f, 0.453f));
        path.AddLines(new[] { at(0.08f, 0.453f), at(0.1f, 0.45f), at(0.084f, 0.382f), at(0.115f, 0.328f), at(0.098f, 0.28f), at(0.21f, 0.095f) });
        path.CloseFigure();
        return path;
    }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        var at = Points(body);
        Body(graphics, body, pen =>
        {
            // The strip between the buttons, each button's rear edge, and its outer edge along G7 and G8.
            graphics.DrawLine(pen, at(0.485f, 0.093f), at(0.523f, 0.549f));
            graphics.DrawLine(pen, at(0.64f, 0.095f), at(0.658f, 0.52f));
            graphics.DrawLine(pen, at(0.255f, 0.563f), at(0.52f, 0.5f));
            graphics.DrawLine(pen, at(0.66f, 0.47f), at(0.905f, 0.513f));
            graphics.DrawLines(pen, new[] { at(0.234f, 0.095f), at(0.22f, 0.43f), at(0.255f, 0.563f) });
            graphics.DrawLine(pen, at(0.105f, 0.274f), at(0.23f, 0.262f));
            graphics.DrawLine(pen, at(0.109f, 0.289f), at(0.25f, 0.561f));
            // The palm: its front edge across to the right side, its rear edge round the logo, and the rear's split.
            graphics.DrawLines(pen, new[] { at(0.192f, 0.624f), at(0.659f, 0.527f), at(0.88f, 0.546f), at(0.878f, 0.668f) });
            graphics.DrawBezier(pen, at(0.878f, 0.668f), at(0.9f, 0.7f), at(0.95f, 0.71f), at(0.975f, 0.745f));
            graphics.DrawBezier(pen, at(0.209f, 0.626f), at(0.215f, 0.72f), at(0.27f, 0.78f), at(0.523f, 0.833f));
            graphics.DrawLine(pen, at(0.523f, 0.833f), at(0.523f, 1));
            graphics.DrawLine(pen, at(0.586f, 0.835f), at(0.611f, 1));
        });
        // The wheel in its slot, then the mode button and G9 below it; the arrows either side for its tilt.
        var slot = new RectangleF(at(0.505f, 0.16f), new SizeF(body.Width * 0.135f, body.Height * 0.175f));
        Ui.Fill(graphics, slot, slot.Width * 0.3f, Theme.PictureBackground, Theme.PictureBackground);
        var wheel = new RectangleF(slot.X + slot.Width * 0.22f, slot.Y + slot.Height * 0.08f, slot.Width * 0.56f, slot.Height * 0.84f);
        Wheel(graphics, wheel, wheel.Width * 0.3f);
        foreach (var button in new[] { new RectangleF(at(0.515f, 0.357f), new SizeF(body.Width * 0.125f, body.Height * 0.066f)),
            new RectangleF(at(0.52f, 0.435f), new SizeF(body.Width * 0.12f, body.Height * 0.078f)) })
            Ui.Fill(graphics, button, 2 * Scale, Theme.KeyOff, Theme.PictureBackground);
        using (var brush = new SolidBrush(Theme.Border))
        {
            graphics.FillPolygon(brush, new[] { at(0.405f, 0.25f), at(0.44f, 0.237f), at(0.44f, 0.263f) });
            graphics.FillPolygon(brush, new[] { at(0.73f, 0.25f), at(0.695f, 0.237f), at(0.695f, 0.263f) });
        }
    }

    // The DPI lights by the side buttons, then the logo.
    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        var at = Points(body);
        using (var pen = new Pen(fill, 1.5f * Scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            for (int dpiLight = 0; dpiLight < 3; dpiLight++)
                graphics.DrawLine(pen, at(0.183f, 0.459f + dpiLight * 0.036f), at(0.168f, 0.483f + dpiLight * 0.036f));
        base.DrawLight(graphics, body, light, fill);
    }
}

// The G502 X family, traced from a line drawing of the G502 X PLUS: the buttons' front edges in one line rising to the right, the
// strip between them with the wheel, its tilt marks and the mode and DPI buttons in a rounded panel, G8 and G7 on the left, the thumb
// rest jutting out below them, the palm with the logo (unlit), and behind it the light strip arching across, then the rear.
class G502XShape : MouseShape
{
    public override float Aspect { get { return 0.596f; } }
    // The strip's middle; the glow reaches along it.
    public override PointF LightAt { get { return new PointF(0.55f, 0.797f); } }
    public override float LightRadius { get { return 0.05f; } }
    public override float GlowReach { get { return 5; } }

    // Clockwise from the left button's front corner: the front, the right button's edge, the right side, the notch at the rear right,
    // the rear, the thumb rest and the left side back up to the corner.
    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddLines(new[] { at(0.28f, 0.057f), at(0.47f, 0.022f), at(0.64f, 0.001f) });
        path.AddBezier(at(0.64f, 0.001f), at(0.72f, 0.02f), at(0.8f, 0.05f), at(0.845f, 0.073f));
        path.AddLine(at(0.845f, 0.073f), at(0.853f, 0.086f));
        path.AddBezier(at(0.853f, 0.086f), at(0.858f, 0.082f), at(0.868f, 0.082f), at(0.877f, 0.09f));
        path.AddBezier(at(0.877f, 0.09f), at(0.92f, 0.18f), at(0.965f, 0.3f), at(0.976f, 0.4f));
        path.AddBezier(at(0.976f, 0.4f), at(0.972f, 0.47f), at(0.97f, 0.52f), at(0.985f, 0.6f));
        path.AddBezier(at(0.985f, 0.6f), at(0.998f, 0.65f), at(0.998f, 0.72f), at(0.975f, 0.77f));
        path.AddBezier(at(0.975f, 0.77f), at(0.955f, 0.82f), at(0.93f, 0.86f), at(0.89f, 0.892f));
        path.AddLines(new[] { at(0.89f, 0.892f), at(0.875f, 0.889f), at(0.848f, 0.912f) });
        path.AddBezier(at(0.848f, 0.912f), at(0.84f, 0.95f), at(0.72f, 0.998f), at(0.57f, 0.998f));
        path.AddBezier(at(0.57f, 0.998f), at(0.42f, 0.998f), at(0.29f, 0.95f), at(0.25f, 0.9f));
        path.AddBezier(at(0.25f, 0.9f), at(0.21f, 0.83f), at(0.17f, 0.775f), at(0.11f, 0.74f));
        path.AddBezier(at(0.11f, 0.74f), at(0.06f, 0.715f), at(0.02f, 0.7f), at(0.005f, 0.68f));
        path.AddBezier(at(0.005f, 0.68f), at(-0.002f, 0.66f), at(0.01f, 0.6f), at(0.03f, 0.52f));
        path.AddLine(at(0.03f, 0.52f), at(0.05f, 0.455f));
        path.AddBezier(at(0.05f, 0.455f), at(0.055f, 0.44f), at(0.065f, 0.43f), at(0.09f, 0.424f));
        path.AddLine(at(0.09f, 0.424f), at(0.097f, 0.42f));
        path.AddBezier(at(0.097f, 0.42f), at(0.09f, 0.39f), at(0.095f, 0.37f), at(0.105f, 0.34f));
        path.AddLine(at(0.105f, 0.34f), at(0.195f, 0.1f));
        path.AddBezier(at(0.195f, 0.1f), at(0.2f, 0.088f), at(0.21f, 0.075f), at(0.23f, 0.067f));
        path.CloseFigure();
        return path;
    }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        var at = Points(body);
        Body(graphics, body, pen =>
        {
            // The left button's outer and rear edges, the right one's rear edge and its outer edge down the right side.
            graphics.DrawLine(pen, at(0.285f, 0.058f), at(0.19f, 0.555f));
            graphics.DrawLine(pen, at(0.19f, 0.555f), at(0.48f, 0.505f));
            graphics.DrawLine(pen, at(0.668f, 0.455f), at(0.935f, 0.41f));
            graphics.DrawBezier(pen, at(0.865f, 0.09f), at(0.9f, 0.15f), at(0.94f, 0.27f), at(0.948f, 0.42f));
            graphics.DrawLine(pen, at(0.852f, 0.095f), at(0.894f, 0.2f));
            // The strip between the buttons, down to its rounded end.
            using (var strip = new GraphicsPath())
            {
                strip.AddLine(at(0.472f, 0.022f), at(0.482f, 0.53f));
                strip.AddBezier(at(0.482f, 0.53f), at(0.482f, 0.55f), at(0.495f, 0.558f), at(0.515f, 0.555f));
                strip.AddLine(at(0.515f, 0.555f), at(0.64f, 0.53f));
                strip.AddBezier(at(0.64f, 0.53f), at(0.66f, 0.526f), at(0.668f, 0.518f), at(0.668f, 0.505f));
                strip.AddLine(at(0.668f, 0.505f), at(0.645f, 0.001f));
                graphics.DrawPath(pen, strip);
            }
            // G8, G7 below it, and the side's edge under them.
            graphics.DrawLines(pen, new[] { at(0.21f, 0.085f), at(0.165f, 0.228f), at(0.25f, 0.233f) });
            graphics.DrawLine(pen, at(0.155f, 0.252f), at(0.24f, 0.24f));
            graphics.DrawLine(pen, at(0.165f, 0.265f), at(0.126f, 0.39f));
            graphics.DrawBezier(pen, at(0.126f, 0.39f), at(0.126f, 0.415f), at(0.14f, 0.43f), at(0.193f, 0.468f));
            graphics.DrawLine(pen, at(0.15f, 0.255f), at(0.106f, 0.4f));
            // The thumb rest's inner edge, and where the body meets it.
            graphics.DrawLine(pen, at(0.093f, 0.428f), at(0.028f, 0.7f));
            graphics.DrawLine(pen, at(0.105f, 0.41f), at(0.21f, 0.7f));
            // The palm's edge, from the left button round in front of the light strip and up the right side to the right button.
            using (var palm = new GraphicsPath())
            {
                palm.AddLine(at(0.17f, 0.555f), at(0.25f, 0.705f));
                palm.AddBezier(at(0.25f, 0.705f), at(0.28f, 0.74f), at(0.32f, 0.756f), at(0.42f, 0.767f));
                palm.AddBezier(at(0.42f, 0.767f), at(0.55f, 0.782f), at(0.7f, 0.782f), at(0.76f, 0.776f));
                palm.AddBezier(at(0.76f, 0.776f), at(0.82f, 0.765f), at(0.85f, 0.69f), at(0.885f, 0.61f));
                palm.AddLine(at(0.885f, 0.61f), at(0.905f, 0.58f));
                palm.AddLine(at(0.905f, 0.58f), at(0.935f, 0.41f));
                graphics.DrawPath(pen, palm);
            }
            // Behind the light strip: the rear's edge from the thumb side round to the notch, and the right side's groove.
            using (var rear = new GraphicsPath())
            {
                rear.AddBezier(at(0.21f, 0.7f), at(0.22f, 0.74f), at(0.27f, 0.765f), at(0.33f, 0.776f));
                rear.AddBezier(at(0.33f, 0.776f), at(0.45f, 0.795f), at(0.63f, 0.812f), at(0.72f, 0.803f));
                rear.AddBezier(at(0.72f, 0.803f), at(0.76f, 0.8f), at(0.79f, 0.81f), at(0.805f, 0.833f));
                rear.AddLine(at(0.805f, 0.833f), at(0.848f, 0.912f));
                graphics.DrawPath(pen, rear);
            }
            graphics.DrawBezier(pen, at(0.885f, 0.62f), at(0.855f, 0.72f), at(0.82f, 0.78f), at(0.848f, 0.845f));
        });
        // The wheel in its slot, the tilt marks either side, then the mode and DPI buttons in their panel.
        var slot = new RectangleF(at(0.508f, 0.163f), new SizeF(body.Width * 0.13f, body.Height * 0.17f));
        Ui.Fill(graphics, slot, slot.Width * 0.3f, Theme.PictureBackground, Theme.PictureBackground);
        var wheel = new RectangleF(slot.X + slot.Width * 0.14f, slot.Y + slot.Height * 0.07f, slot.Width * 0.66f, slot.Height * 0.83f);
        Wheel(graphics, wheel, wheel.Width * 0.3f);
        using (var brush = new SolidBrush(Theme.Border))
        {
            graphics.FillPolygon(brush, new[] { at(0.435f, 0.25f), at(0.453f, 0.239f), at(0.453f, 0.261f) });
            graphics.FillPolygon(brush, new[] { at(0.702f, 0.249f), at(0.684f, 0.238f), at(0.684f, 0.26f) });
        }
        var panel = new RectangleF(at(0.533f, 0.35f), new SizeF(body.Width * 0.092f, body.Height * 0.145f));
        Ui.Fill(graphics, panel, panel.Width * 0.25f, Theme.PictureBackground, Theme.PictureBackground);
        foreach (var button in new[] { new RectangleF(at(0.543f, 0.365f), new SizeF(body.Width * 0.068f, body.Height * 0.055f)),
            new RectangleF(at(0.543f, 0.432f), new SizeF(body.Width * 0.068f, body.Height * 0.058f)) })
            Ui.Fill(graphics, button, 2 * Scale, Theme.KeyOff, Theme.PictureBackground);
        using (var pen = new Pen(Theme.Border, 1 * Scale))
        {
            float ring = body.Width * 0.014f;
            var middle = at(0.578f, 0.388f);
            graphics.DrawEllipse(pen, middle.X - ring, middle.Y - ring, 2 * ring, 2 * ring);
        }
        float logo = body.Width * 0.075f;
        var palmMiddle = at(0.35f, 0.61f);
        Logo.Paint(graphics, new RectangleF(palmMiddle.X - logo, palmMiddle.Y - logo, 2 * logo, 2 * logo), Theme.Border, Theme.KeyOff);
    }

    // The light strip, arching across behind the palm.
    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        var at = Points(body);
        using (var pen = new Pen(fill, body.Height * 0.016f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            graphics.DrawBezier(pen, at(0.33f, 0.776f), at(0.45f, 0.797f), at(0.65f, 0.806f), at(0.765f, 0.797f));
    }
}

// The G705, traced from a line drawing of its top: the buttons either side of the wheel and the DPI button, the top shell's edge
// round them and the palm with the logo (unlit), two side buttons on the left, the band below the shell at the rear, and the light:
// the ring between the palm and the shell's edge, from the sides round the rear, as on a photo of the mouse lit. Each array is a start
// point, then Bezier segments (two control points and an end).
class G705Shape : MouseShape
{
    public override float Aspect { get { return 0.651f; } }
    // The ring's middle at the rear; the glow reaches along it.
    public override PointF LightAt { get { return new PointF(0.52f, 0.945f); } }
    public override float LightRadius { get { return 0.03f; } }
    public override float GlowReach { get { return 6; } }

    static readonly float[] OutlinePoints =
    {
        0.482f, 0.002f, 0.388f, 0.009f, 0.285f, 0.046f, 0.223f, 0.094f, 0.167f, 0.137f, 0.137f, 0.191f, 0.11f, 0.292f, 0.105f, 0.315f,
        0.093f, 0.37f, 0.093f, 0.373f, 0.093f, 0.374f, 0.091f, 0.375f, 0.09f, 0.375f, 0.082f, 0.375f, 0.079f, 0.38f, 0.076f, 0.402f,
        0.071f, 0.437f, 0.069f, 0.463f, 0.073f, 0.468f, 0.075f, 0.472f, 0.073f, 0.478f, 0.051f, 0.531f, 0.01f, 0.628f, 0f, 0.675f,
        0.009f, 0.728f, 0.034f, 0.883f, 0.252f, 1f, 0.519f, 1f, 0.604f, 1f, 0.648f, 0.993f, 0.719f, 0.967f, 0.834f, 0.926f, 0.917f,
        0.854f, 0.951f, 0.764f, 0.967f, 0.722f, 0.985f, 0.645f, 0.994f, 0.575f, 0.999f, 0.54f, 1f, 0.435f, 0.996f, 0.394f, 0.988f,
        0.323f, 0.972f, 0.241f, 0.96f, 0.208f, 0.92f, 0.102f, 0.788f, 0.024f, 0.616f, 0.004f, 0.593f, 0.001f, 0.509f, 0f, 0.482f,
        0.002f
    };
    static readonly float[] ShellPoints =
    {
        0.609f, 0.008f, 0.73f, 0.021f, 0.842f, 0.068f, 0.904f, 0.132f, 0.95f, 0.181f, 0.967f, 0.231f, 0.987f, 0.381f, 0.991f, 0.411f,
        0.991f, 0.527f, 0.987f, 0.554f, 0.966f, 0.7f, 0.922f, 0.791f, 0.836f, 0.866f, 0.677f, 1.004f, 0.386f, 1.001f, 0.238f, 0.86f,
        0.217f, 0.84f, 0.172f, 0.777f, 0.149f, 0.734f, 0.126f, 0.692f, 0.099f, 0.611f, 0.093f, 0.562f, 0.077f, 0.451f, 0.112f, 0.261f,
        0.165f, 0.17f, 0.2f, 0.107f, 0.264f, 0.062f, 0.361f, 0.031f, 0.403f, 0.018f, 0.434f, 0.012f, 0.489f, 0.006f, 0.508f, 0.004f,
        0.584f, 0.006f, 0.609f, 0.008f
    };
    static readonly float[] LeftButtonPoints =
    {
        0.477f, 0.013f, 0.399f, 0.02f, 0.326f, 0.046f, 0.256f, 0.091f, 0.178f, 0.142f, 0.152f, 0.192f, 0.112f, 0.373f, 0.1f, 0.428f,
        0.118f, 0.452f, 0.17f, 0.452f, 0.188f, 0.452f, 0.19f, 0.451f, 0.336f, 0.425f, 0.441f, 0.407f, 0.452f, 0.403f, 0.468f, 0.381f,
        0.468f, 0.381f, 0.474f, 0.373f, 0.474f, 0.373f, 0.474f, 0.373f, 0.475f, 0.262f, 0.475f, 0.262f, 0.476f, 0.152f, 0.476f, 0.151f,
        0.481f, 0.144f, 0.491f, 0.13f, 0.509f, 0.121f, 0.531f, 0.119f, 0.531f, 0.119f, 0.542f, 0.118f, 0.542f, 0.118f, 0.542f, 0.118f,
        0.542f, 0.065f, 0.542f, 0.065f, 0.542f, 0.065f, 0.542f, 0.012f, 0.542f, 0.012f, 0.542f, 0.012f, 0.517f, 0.012f, 0.517f, 0.012f,
        0.503f, 0.012f, 0.485f, 0.013f, 0.477f, 0.013f
    };
    static readonly float[] RightButtonPoints =
    {
        0.554f, 0.011f, 0.553f, 0.012f, 0.553f, 0.036f, 0.553f, 0.065f, 0.553f, 0.065f, 0.553f, 0.118f, 0.553f, 0.118f, 0.553f, 0.118f,
        0.566f, 0.12f, 0.566f, 0.12f, 0.59f, 0.123f, 0.606f, 0.13f, 0.614f, 0.141f, 0.62f, 0.15f, 0.621f, 0.174f, 0.621f, 0.277f,
        0.621f, 0.277f, 0.621f, 0.372f, 0.621f, 0.372f, 0.621f, 0.372f, 0.629f, 0.382f, 0.629f, 0.382f, 0.646f, 0.404f, 0.664f, 0.411f,
        0.742f, 0.426f, 0.773f, 0.432f, 0.821f, 0.441f, 0.848f, 0.447f, 0.915f, 0.461f, 0.936f, 0.462f, 0.957f, 0.452f, 0.977f, 0.442f,
        0.981f, 0.42f, 0.974f, 0.368f, 0.97f, 0.338f, 0.957f, 0.252f, 0.953f, 0.235f, 0.944f, 0.191f, 0.902f, 0.131f, 0.858f, 0.099f,
        0.808f, 0.062f, 0.731f, 0.033f, 0.647f, 0.019f, 0.614f, 0.014f, 0.558f, 0.009f, 0.554f, 0.011f
    };
    static readonly float[] PalmPoints =
    {
        0.501f, 0.434f, 0.441f, 0.439f, 0.18f, 0.485f, 0.153f, 0.496f, 0.12f, 0.508f, 0.099f, 0.533f, 0.099f, 0.56f, 0.099f, 0.592f,
        0.127f, 0.672f, 0.157f, 0.725f, 0.242f, 0.879f, 0.452f, 0.964f, 0.643f, 0.923f, 0.773f, 0.895f, 0.871f, 0.813f, 0.927f, 0.687f,
        0.932f, 0.676f, 0.936f, 0.665f, 0.937f, 0.664f, 0.937f, 0.663f, 0.94f, 0.661f, 0.943f, 0.661f, 0.957f, 0.661f, 0.963f, 0.656f,
        0.968f, 0.634f, 0.979f, 0.593f, 0.979f, 0.585f, 0.966f, 0.582f, 0.966f, 0.582f, 0.96f, 0.581f, 0.96f, 0.581f, 0.96f, 0.581f,
        0.959f, 0.562f, 0.959f, 0.562f, 0.958f, 0.54f, 0.956f, 0.536f, 0.946f, 0.525f, 0.926f, 0.503f, 0.872f, 0.487f, 0.724f, 0.459f,
        0.588f, 0.434f, 0.553f, 0.43f, 0.501f, 0.434f
    };
    static readonly float[] FrontSideButtonPoints =
    {
        0.091f, 0.382f, 0.089f, 0.389f, 0.084f, 0.438f, 0.084f, 0.449f, 0.084f, 0.454f, 0.083f, 0.462f, 0.082f, 0.465f, 0.08f, 0.471f,
        0.08f, 0.471f, 0.077f, 0.467f, 0.073f, 0.462f, 0.081f, 0.384f, 0.086f, 0.38f, 0.09f, 0.377f, 0.093f, 0.377f, 0.091f, 0.382f
    };
    static readonly float[] BackSideButtonPoints =
    {
        0.082f, 0.511f, 0.083f, 0.515f, 0.084f, 0.524f, 0.084f, 0.53f, 0.084f, 0.537f, 0.085f, 0.549f, 0.086f, 0.557f, 0.087f, 0.565f,
        0.089f, 0.577f, 0.089f, 0.583f, 0.091f, 0.594f, 0.089f, 0.597f, 0.084f, 0.591f, 0.079f, 0.585f, 0.071f, 0.511f, 0.075f, 0.506f,
        0.079f, 0.501f, 0.081f, 0.503f, 0.082f, 0.511f
    };
    static readonly float[] BandPoints =
    {
        0.073f, 0.557f, 0.076f, 0.588f, 0.077f, 0.593f, 0.086f, 0.596f, 0.091f, 0.598f, 0.093f, 0.6f, 0.094f, 0.605f, 0.095f, 0.609f,
        0.103f, 0.634f, 0.113f, 0.661f, 0.133f, 0.72f, 0.144f, 0.742f, 0.18f, 0.795f, 0.187f, 0.805f, 0.199f, 0.821f, 0.207f, 0.832f,
        0.262f, 0.905f, 0.355f, 0.952f, 0.475f, 0.968f, 0.506f, 0.972f, 0.58f, 0.972f, 0.61f, 0.967f, 0.781f, 0.942f, 0.902f, 0.849f,
        0.959f, 0.697f, 0.963f, 0.686f, 0.967f, 0.675f, 0.967f, 0.674f, 0.967f, 0.672f, 0.967f, 0.671f, 0.968f, 0.673f, 0.971f, 0.68f,
        0.947f, 0.757f, 0.935f, 0.783f, 0.897f, 0.862f, 0.82f, 0.926f, 0.714f, 0.963f, 0.643f, 0.989f, 0.605f, 0.995f, 0.518f, 0.995f,
        0.315f, 0.995f, 0.137f, 0.927f, 0.056f, 0.818f, 0.026f, 0.777f, 0.014f, 0.743f, 0.014f, 0.695f, 0.014f, 0.65f, 0.023f, 0.617f,
        0.051f, 0.55f, 0.051f, 0.55f, 0.067f, 0.51f, 0.067f, 0.51f, 0.067f, 0.51f, 0.069f, 0.521f, 0.069f, 0.521f, 0.069f, 0.526f,
        0.071f, 0.543f, 0.073f, 0.557f
    };

    static GraphicsPath Trace(Func<float, float, PointF> at, float[] points, bool close)
    {
        var path = new GraphicsPath();
        for (int i = 2; i + 5 < points.Length; i += 6)
            path.AddBezier(at(points[i - 2], points[i - 1]), at(points[i], points[i + 1]), at(points[i + 2], points[i + 3]),
                at(points[i + 4], points[i + 5]));
        if (close) path.CloseFigure();
        return path;
    }

    public override GraphicsPath Outline(RectangleF box) { return Trace(Points(box), OutlinePoints, true); }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        var at = Points(body);
        Body(graphics, body, pen =>
        {
            foreach (var points in new[] { ShellPoints, LeftButtonPoints, RightButtonPoints, PalmPoints, FrontSideButtonPoints,
                BackSideButtonPoints, BandPoints })
                using (var path = Trace(at, points, true)) graphics.DrawPath(pen, path);
        });
        var slot = new RectangleF(at(0.485f, 0.123f), new SizeF(body.Width * 0.123f, body.Height * 0.169f));
        Ui.Fill(graphics, slot, slot.Width * 0.35f, Theme.PictureBackground, Theme.PictureBackground);
        var wheel = new RectangleF(slot.X + slot.Width * 0.2f, slot.Y + slot.Height * 0.07f, slot.Width * 0.6f, slot.Height * 0.86f);
        Wheel(graphics, wheel, wheel.Width * 0.3f);
        var dpiButton = new RectangleF(at(0.513f, 0.314f), new SizeF(body.Width * 0.069f, body.Height * 0.086f));
        Ui.Fill(graphics, dpiButton, dpiButton.Width / 2, Theme.KeyOff, Theme.PictureBackground);
        float logo = body.Width * 0.095f;
        var logoMiddle = at(0.539f, 0.71f);
        Logo.Paint(graphics, new RectangleF(logoMiddle.X - logo, logoMiddle.Y - logo, 2 * logo, 2 * logo), Theme.Border, Theme.KeyOff);
    }

    // Inside the shell's edge and outside the palm, behind the buttons: where the palm's sides meet the shell, round the rear.
    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        var at = Points(body);
        using (var shell = Trace(at, ShellPoints, true))
        using (var palm = Trace(at, PalmPoints, true))
        using (var ring = new Region(shell))
        using (var brush = new SolidBrush(fill))
        {
            ring.Exclude(palm);
            ring.Intersect(RectangleF.FromLTRB(body.Left, body.Top + body.Height * 0.6f, body.Right, body.Bottom));
            graphics.FillRegion(brush, ring);
        }
    }
}

// The G305 (and G304), traced from its top view (62.1 by 116.6 mm): the buttons' front edges straight down from the strip to sharp
// corners, the sides splaying out straight to the buttons' rear edges, each with a second line inside it, then the palm, an egg
// narrowing to the rear. The dark strip between the buttons holds the wheel, the DPI button and the LED under it, its one light
// (docs/G305.md); two side buttons on the left, two small rings and the logo, unlit, on the palm.
class G305Shape : MouseShape
{
    public override float Aspect { get { return 0.54f; } }
    public override PointF LightAt { get { return new PointF(0.503f, 0.436f); } }
    public override float LightRadius { get { return 0.025f; } }
    // The LED is small: its glow reaches further for its size.
    public override float GlowReach { get { return 5; } }

    // Symmetric, clockwise from the front's middle, the strip within it.
    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddBezier(at(0.5f, 0.004f), at(0.535f, 0.005f), at(0.56f, 0.008f), at(0.575f, 0.012f));
        path.AddBezier(at(0.575f, 0.012f), at(0.7f, 0.028f), at(0.83f, 0.058f), at(0.895f, 0.083f));
        path.AddBezier(at(0.895f, 0.083f), at(0.905f, 0.088f), at(0.91f, 0.095f), at(0.912f, 0.105f));
        path.AddLine(at(0.912f, 0.105f), at(0.998f, 0.48f));
        path.AddBezier(at(0.998f, 0.48f), at(1.01f, 0.82f), at(0.78f, 1), at(0.5f, 1));
        path.AddBezier(at(0.5f, 1), at(0.22f, 1), at(-0.01f, 0.82f), at(0.002f, 0.48f));
        path.AddLine(at(0.002f, 0.48f), at(0.088f, 0.105f));
        path.AddBezier(at(0.088f, 0.105f), at(0.09f, 0.095f), at(0.095f, 0.088f), at(0.105f, 0.083f));
        path.AddBezier(at(0.105f, 0.083f), at(0.17f, 0.058f), at(0.3f, 0.028f), at(0.43f, 0.012f));
        path.AddBezier(at(0.43f, 0.012f), at(0.445f, 0.008f), at(0.47f, 0.005f), at(0.5f, 0.004f));
        path.CloseFigure();
        return path;
    }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        var at = Points(body);
        using (var outline = Outline(body))
        {
            outline.Flatten();
            var points = outline.PathPoints;
            // The side buttons along the left edge, half out of it.
            foreach (var button in new[] { new[] { 0.338f, 0.475f }, new[] { 0.496f, 0.64f } })
            {
                // Each end shortened by the pen's round cap, so the gap between the two shows.
                float top = body.Y + body.Height * button[0] + 3.5f * Scale, bottom = body.Y + body.Height * button[1] - 3.5f * Scale;
                var edge = Enumerable.Range(0, 9).Select(step => top + (bottom - top) * step / 8)
                    .Select(y => new PointF(LeftEdge(points, y) - 1.5f * Scale, y)).ToArray();
                using (var border = new Pen(Theme.Border, 7 * Scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    graphics.DrawLines(border, edge);
                using (var fill = new Pen(Theme.KeyOff, 5 * Scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    graphics.DrawLines(fill, edge);
            }
        }
        Body(graphics, body, pen =>
        {
            // The buttons' rear edges, from the sides up to the strip, and the second line inside each side, which ends at them.
            graphics.DrawLine(pen, at(0, 0.482f), at(0.43f, 0.403f));
            graphics.DrawLine(pen, at(0.575f, 0.403f), at(1, 0.482f));
            graphics.DrawLine(pen, at(0.126f, 0.1f), at(0.06f, 0.471f));
            graphics.DrawLine(pen, at(0.874f, 0.1f), at(0.94f, 0.471f));
        });
        // The strip from the front to below the LED, within the outline, the wheel in it and the DPI button.
        var strip = new RectangleF(at(0.43f, -0.05f), new SizeF(body.Width * 0.145f, body.Height * 0.532f));
        using (var outline = Outline(body))
        {
            graphics.SetClip(outline);
            Ui.Fill(graphics, strip, strip.Width * 0.45f, Theme.PictureBackground, Theme.PictureBackground);
            graphics.ResetClip();
        }
        Wheel(graphics, new RectangleF(at(0.447f, 0.122f), new SizeF(body.Width * 0.113f, body.Height * 0.187f)), body.Width * 0.03f);
        Ui.Fill(graphics, new RectangleF(at(0.455f, 0.338f), new SizeF(body.Width * 0.092f, body.Height * 0.072f)), body.Width * 0.04f,
            Theme.KeyOff, Theme.Border);
        // Two small rings behind the strip, then the logo, not lit.
        if (Rings)
            using (var pen = new Pen(Theme.Border, 1 * Scale))
                foreach (var down in new[] { 0.532f, 0.561f })
                    graphics.DrawEllipse(pen, at(0.503f, down).X - 2 * Scale, at(0.503f, down).Y - 2 * Scale, 4 * Scale, 4 * Scale);
        float logo = body.Width * LogoRadius;
        var palm = at(0.503f, LogoDown);
        Logo.Paint(graphics, new RectangleF(palm.X - logo, palm.Y - logo, 2 * logo, 2 * logo), Theme.Border, Theme.KeyOff);
    }

    protected virtual bool Rings { get { return true; } }
    protected const float LogoDown = 0.791f, LogoRadius = 0.105f;

    // The outline's leftmost x at a height, from its flattened points.
    static float LeftEdge(PointF[] points, float y)
    {
        float left = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            PointF from = points[i], to = points[(i + 1) % points.Length];
            if ((y < from.Y && y < to.Y) || (y > from.Y && y > to.Y)) continue;
            float x = Math.Abs(to.Y - from.Y) < 0.001f ? Math.Min(from.X, to.X) : from.X + (to.X - from.X) * (y - from.Y) / (to.Y - from.Y);
            left = Math.Min(left, x);
        }
        return left;
    }

    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        using (var brush = new SolidBrush(fill)) graphics.FillEllipse(brush, light);
    }
}

// The G203 and G102 (one mouse, sold under both names), on the G305's outline, which is close: the lit logo on the palm and the strip
// along the rear edge, from the sides by the side buttons round the back (from a product photo of the LIGHTSYNC), both in the light's
// colour; no rings behind the wheel.
class G203Shape : G305Shape
{
    public override PointF LightAt { get { return new PointF(0.503f, LogoDown); } }
    public override float LightRadius { get { return LogoRadius; } }
    public override float GlowReach { get { return 2.4f; } }

    protected override bool Rings { get { return false; } }

    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        using (var outline = Outline(body))
        {
            graphics.SetClip(outline);
            var rear = new RectangleF(body.X - body.Width, body.Y + body.Height * 0.55f, 3 * body.Width, body.Height);
            graphics.SetClip(rear, CombineMode.Intersect);
            using (var pen = new Pen(fill, 5 * Scale)) graphics.DrawPath(pen, outline);
            graphics.ResetClip();
        }
        Logo.Paint(graphics, light, fill, Theme.KeyOff);
    }
}

// The G604, traced from the outline in its manual: the front's left corner with the DPI + and - buttons on the left edge, the thumb
// rest flaring out below them with the six thumb buttons in three pairs on the body's side, the strip with the tilting wheel, the
// wheel mode and connection buttons in a pill behind it, the LED below it and the logo, unlit, on the right. Which light 0x8070's
// one zone drives isn't known; the LED is the one the outline shows.
class G604Shape : MouseShape
{
    public override float Aspect { get { return 0.6f; } }
    public override PointF LightAt { get { return new PointF(0.575f, 0.533f); } }
    public override float LightRadius { get { return 0.02f; } }
    public override float GlowReach { get { return 5; } }

    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddBezier(at(0.597f, 0.002f), at(0.768f, 0.005f), at(0.922f, 0.082f), at(0.956f, 0.204f));
        path.AddBezier(at(0.956f, 0.204f), at(0.99f, 0.357f), at(0.998f, 0.561f), at(0.99f, 0.714f));
        path.AddBezier(at(0.99f, 0.714f), at(0.981f, 0.898f), at(0.785f, 1), at(0.529f, 1));
        path.AddBezier(at(0.529f, 1), at(0.358f, 1), at(0.256f, 0.918f), at(0.239f, 0.806f));
        path.AddBezier(at(0.239f, 0.806f), at(0.222f, 0.714f), at(0.119f, 0.673f), at(0.051f, 0.612f));
        path.AddBezier(at(0.051f, 0.612f), at(0, 0.561f), at(0, 0.48f), at(0.051f, 0.429f));
        path.AddBezier(at(0.051f, 0.429f), at(0.094f, 0.393f), at(0.137f, 0.378f), at(0.154f, 0.362f));
        path.AddLines(new[] { at(0.154f, 0.362f), at(0.184f, 0.352f), at(0.184f, 0.194f), at(0.213f, 0.179f) });
        path.AddBezier(at(0.213f, 0.179f), at(0.247f, 0.092f), at(0.41f, 0.005f), at(0.597f, 0.002f));
        path.CloseFigure();
        return path;
    }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        var at = Points(body);
        Body(graphics, body, pen =>
        {
            // The strip's edges, the buttons' rear edges either side of the pill, the DPI buttons' inner edge and the line between
            // them, the body's side along the thumb buttons, and the palm's rear edge.
            graphics.DrawLine(pen, at(0.509f, 0), at(0.515f, 0.327f));
            graphics.DrawLine(pen, at(0.64f, 0), at(0.635f, 0.327f));
            graphics.DrawLine(pen, at(0.205f, 0.456f), at(0.515f, 0.429f));
            graphics.DrawLine(pen, at(0.635f, 0.413f), at(0.952f, 0.386f));
            graphics.DrawLine(pen, at(0.273f, 0.184f), at(0.273f, 0.352f));
            graphics.DrawLine(pen, at(0.184f, 0.261f), at(0.273f, 0.261f));
            graphics.DrawLine(pen, at(0.184f, 0.352f), at(0.273f, 0.352f));
            graphics.DrawBezier(pen, at(0.205f, 0.36f), at(0.2f, 0.5f), at(0.21f, 0.65f), at(0.239f, 0.806f));
            graphics.DrawLine(pen, at(0.239f, 0.791f), at(0.976f, 0.702f));
        });
        // The thumb buttons, a pair each, on the body's side.
        foreach (var button in new[] { new[] { 0.372f, 0.446f }, new[] { 0.468f, 0.558f }, new[] { 0.575f, 0.655f } })
        {
            var rectangle = new RectangleF(at(0.15f, button[0]), new SizeF(body.Width * 0.06f, body.Height * (button[1] - button[0])));
            Ui.Fill(graphics, rectangle, 2 * Scale, Theme.KeyOff, Theme.Border);
        }
        // The wheel, its tilt arrows, and the pill behind it with the wheel mode and connection buttons.
        Wheel(graphics, new RectangleF(at(0.538f, 0.163f), new SizeF(body.Width * 0.076f, body.Height * 0.153f)), body.Width * 0.02f);
        using (var brush = new SolidBrush(Theme.Border))
        {
            graphics.FillPolygon(brush, new[] { at(0.46f, 0.253f), at(0.49f, 0.24f), at(0.49f, 0.266f) });
            graphics.FillPolygon(brush, new[] { at(0.683f, 0.253f), at(0.653f, 0.24f), at(0.653f, 0.266f) });
        }
        var pill = new RectangleF(at(0.522f, 0.33f), new SizeF(body.Width * 0.106f, body.Height * 0.165f));
        Ui.Fill(graphics, pill, pill.Width / 2, Theme.PictureBackground, Theme.PictureBackground);
        foreach (var buttonTop in new[] { 0.367f, 0.423f })
            Ui.Fill(graphics, new RectangleF(at(0.543f, buttonTop), new SizeF(body.Width * 0.063f, body.Height * 0.051f)), 3 * Scale,
                Theme.KeyOff, Theme.Border);
        float logoRadius = body.Width * 0.07f;
        var palm = at(0.776f, 0.474f);
        Logo.Paint(graphics, new RectangleF(palm.X - logoRadius, palm.Y - logoRadius, 2 * logoRadius, 2 * logoRadius), Theme.Border,
            Theme.KeyOff);
    }

    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        using (var brush = new SolidBrush(fill)) graphics.FillEllipse(brush, light);
    }
}

// The G9x, from an outline the user drew of theirs: narrow at the front, wide at the rear, the long buttons, the wheel's strip
// between them, the two thumb buttons on the left, and the four DPI LEDs across the left button, lit in the mouse's colour (0x57).
// The G9 before it has the same body.
class G9xShape : MouseShape
{
    public override float Aspect { get { return 0.73f; } }
    public override PointF LightAt { get { return new PointF(0.397f, 0.42f); } }
    public override float LightRadius { get { return 0.1f; } }
    public override float GlowReach { get { return 1.8f; } }

    public override GraphicsPath Outline(RectangleF box)
    {
        var at = Points(box);
        var path = new GraphicsPath();
        path.AddLines(new[]
        {
            at(0.916f, 0.023f), at(0.719f, 0.001f), at(0.534f, 0), at(0.431f, 0.009f), at(0.277f, 0.029f), at(0.263f, 0.034f),
            at(0.248f, 0.045f), at(0.217f, 0.081f), at(0.17f, 0.15f), at(0.136f, 0.207f), at(0.074f, 0.323f), at(0.04f, 0.398f),
            at(0.014f, 0.467f), at(0.004f, 0.501f), at(0, 0.536f), at(0, 0.573f), at(0.005f, 0.602f), at(0.022f, 0.64f),
            at(0.041f, 0.671f), at(0.128f, 0.784f), at(0.193f, 0.862f), at(0.234f, 0.902f), at(0.279f, 0.939f), at(0.316f, 0.965f),
            at(0.364f, 0.986f), at(0.395f, 0.994f), at(0.431f, 0.999f), at(0.549f, 1), at(0.585f, 0.998f), at(0.628f, 0.994f),
            at(0.676f, 0.987f), at(0.727f, 0.976f), at(0.763f, 0.965f), at(0.783f, 0.956f), at(0.806f, 0.942f), at(0.841f, 0.911f),
            at(0.887f, 0.847f), at(0.924f, 0.787f), at(0.945f, 0.746f), at(0.972f, 0.689f), at(0.985f, 0.651f), at(0.996f, 0.614f),
            at(1, 0.579f), at(1, 0.427f), at(0.977f, 0.236f), at(0.948f, 0.063f), at(0.943f, 0.046f), at(0.938f, 0.036f),
            at(0.928f, 0.028f)
        });
        path.CloseFigure();
        return path;
    }

    public override void Draw(Graphics graphics, RectangleF body)
    {
        var at = Points(body);
        Body(graphics, body, pen =>
        {
            // The buttons' outer edges and rear edge, the wheel's strip, and the DPI LEDs' panel, which closes the strip.
            graphics.DrawLines(pen, new[]
            {
                at(0.275f, 0.03f), at(0.241f, 0.654f), at(0.39f, 0.658f), at(0.488f, 0.656f), at(0.604f, 0.648f), at(0.783f, 0.627f),
                at(0.815f, 0.619f), at(0.838f, 0.609f), at(0.877f, 0.577f), at(0.899f, 0.546f), at(0.913f, 0.514f), at(0.925f, 0.472f),
                at(0.931f, 0.425f), at(0.925f, 0.026f)
            });
            graphics.DrawLine(pen, at(0.565f, 0), at(0.565f, 0.445f));
            graphics.DrawLines(pen, new[] { at(0.684f, 0.001f), at(0.684f, 0.305f), at(0.689f, 0.436f) });
            graphics.DrawLine(pen, at(0.257f, 0.356f), at(0.565f, 0.334f));
            graphics.DrawLine(pen, at(0.255f, 0.394f), at(0.565f, 0.372f));
            graphics.DrawLine(pen, at(0.251f, 0.469f), at(0.689f, 0.436f));
        });
        foreach (var button in new[] { new[] { 0.36f, 0.475f }, new[] { 0.487f, 0.646f } })
        {
            var rectangle = new RectangleF(at(0.12f, button[0]), new SizeF(body.Width * 0.036f, body.Height * (button[1] - button[0])));
            Ui.Fill(graphics, rectangle, rectangle.Width / 2, Theme.KeyOff, Theme.Border);
        }
        Wheel(graphics, new RectangleF(at(0.577f, 0.121f), new SizeF(body.Width * 0.087f, body.Height * 0.138f)), body.Width * 0.04f);
    }

    // The four LEDs, short slanted strokes.
    public override void DrawLight(Graphics graphics, RectangleF body, RectangleF light, Color fill)
    {
        var at = Points(body);
        using (var pen = new Pen(fill, Math.Max(2, body.Width * 0.022f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            foreach (var led in new[] { 0.3f, 0.36f, 0.419f, 0.478f })
            {
                float rise = (led - 0.3f) * 0.1f;
                graphics.DrawLine(pen, at(led, 0.438f - rise), at(led + 0.016f, 0.421f - rise));
            }
    }
}
