using System.Windows;
using System.Windows.Media;

namespace SunWukongCursor;

public enum CharacterState { Idle, Point, Fly, Strike }

public sealed class WukongDrawing : FrameworkElement
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(CharacterState), typeof(WukongDrawing),
        new FrameworkPropertyMetadata(CharacterState.Idle, FrameworkPropertyMetadataOptions.AffectsRender));
    public CharacterState State { get => (CharacterState)GetValue(StateProperty); set => SetValue(StateProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.PushTransform(new ScaleTransform(ActualWidth / 250, ActualHeight / 250));
        var gold = new SolidColorBrush(Color.FromRgb(242, 184, 75));
        var brightGold = new SolidColorBrush(Color.FromRgb(255, 213, 112));
        var red = new SolidColorBrush(Color.FromRgb(189, 64, 51));
        var dark = new SolidColorBrush(Color.FromRgb(41, 34, 39));
        var skin = new SolidColorBrush(Color.FromRgb(230, 161, 105));
        var cream = new SolidColorBrush(Color.FromRgb(255, 238, 197));
        var outline = new Pen(new SolidColorBrush(Color.FromRgb(72, 45, 34)), 2.5);

        if (State == CharacterState.Fly)
        {
            var cloud = new SolidColorBrush(Color.FromRgb(249, 201, 107));
            dc.DrawEllipse(cloud, null, new Point(120, 169), 68, 21);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 225, 160)), null, new Point(92, 166), 28, 19);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 225, 160)), null, new Point(149, 163), 31, 22);
            dc.DrawEllipse(gold, null, new Point(116, 124), 24, 34);
            dc.DrawLine(new Pen(red, 7), new Point(105, 114), new Point(78, 138));
            dc.DrawLine(new Pen(red, 7), new Point(132, 115), new Point(152, 139));
            dc.DrawLine(new Pen(gold, 6), new Point(106, 147), new Point(86, 158));
            dc.DrawLine(new Pen(gold, 6), new Point(128, 146), new Point(149, 157));
            DrawHead(dc, gold, brightGold, red, dark, skin, cream, outline, 116, 79);
            dc.DrawLine(new Pen(brightGold, 8), new Point(137, 105), new Point(181, 73));
            dc.DrawEllipse(red, null, new Point(181, 73), 8, 7);
            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(80, 255, 231, 166)), 2), new Point(40, 115), new Point(69, 110));
            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(100, 255, 231, 166)), 2), new Point(27, 130), new Point(62, 127));
        }
        else
        {
            dc.DrawEllipse(gold, null, new Point(122, 170), 27, 39);
            dc.DrawEllipse(red, null, new Point(122, 168), 23, 5);
            dc.DrawRoundedRectangle(red, null, new Rect(101, 143, 42, 14), 5, 5);
            dc.DrawRoundedRectangle(brightGold, null, new Rect(118, 148, 8, 12), 2, 2);
            dc.DrawLine(new Pen(red, 7), new Point(104, 157), new Point(89, 177));
            dc.DrawLine(new Pen(red, 7), new Point(139, 157), new Point(154, 173));
            if (State == CharacterState.Idle)
            {
                dc.DrawLine(new Pen(gold, 7), new Point(102, 170), new Point(102, 199));
                dc.DrawLine(new Pen(gold, 7), new Point(141, 170), new Point(145, 198));
            }
            else if (State == CharacterState.Point)
            {
                dc.DrawLine(new Pen(gold, 7), new Point(102, 168), new Point(89, 155));
                dc.DrawLine(new Pen(brightGold, 5), new Point(89, 155), new Point(56, 141));
                dc.DrawEllipse(red, null, new Point(55, 141), 4, 4);
            }
            else
            {
                dc.DrawLine(new Pen(gold, 7), new Point(102, 167), new Point(86, 147));
                dc.DrawLine(new Pen(gold, 7), new Point(140, 165), new Point(158, 142));
            }
            dc.DrawLine(new Pen(dark, 8), new Point(109, 199), new Point(105, 215));
            dc.DrawLine(new Pen(dark, 8), new Point(136, 199), new Point(140, 215));
            DrawHead(dc, gold, brightGold, red, dark, skin, cream, outline, 122, 111);
            if (State == CharacterState.Idle)
            {
                dc.DrawLine(new Pen(brightGold, 8), new Point(157, 132), new Point(179, 101));
                dc.DrawEllipse(red, null, new Point(179, 101), 8, 7);
            }
            else if (State == CharacterState.Point)
            {
                dc.DrawLine(new Pen(brightGold, 7), new Point(174, 80), new Point(67, 184));
                dc.DrawEllipse(red, null, new Point(176, 78), 7, 7);
                dc.DrawEllipse(brightGold, null, new Point(68, 184), 5, 5);
            }
            else
            {
                dc.DrawLine(new Pen(brightGold, 9), new Point(87, 160), new Point(178, 70));
                dc.DrawEllipse(red, null, new Point(181, 67), 9, 8);
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(180, 255, 229, 162)), 3), new Point(158, 66), new Point(192, 38));
            }
        }
        dc.Pop();
    }

    private static void DrawHead(DrawingContext dc, Brush gold, Brush brightGold, Brush red, Brush dark,
        Brush skin, Brush cream, Pen outline, double x, double y)
    {
        dc.DrawEllipse(gold, outline, new Point(x, y + 5), 30, 31);
        dc.DrawEllipse(skin, outline, new Point(x, y + 11), 21, 24);
        dc.DrawEllipse(dark, null, new Point(x - 8, y + 10), 3, 4);
        dc.DrawEllipse(dark, null, new Point(x + 8, y + 10), 3, 4);
        dc.DrawEllipse(cream, null, new Point(x - 19, y + 15), 9, 5);
        dc.DrawEllipse(cream, null, new Point(x + 19, y + 15), 9, 5);
        dc.DrawEllipse(dark, null, new Point(x, y + 1), 9, 4);
        dc.DrawGeometry(red, null, Triangle(new Point(x - 28, y - 12), new Point(x - 15, y - 7), new Point(x - 25, y + 4)));
        dc.DrawGeometry(red, null, Triangle(new Point(x + 28, y - 12), new Point(x + 15, y - 7), new Point(x + 25, y + 4)));
        dc.DrawRoundedRectangle(brightGold, outline, new Rect(x - 20, y - 22, 40, 10), 5, 5);
        dc.DrawEllipse(red, null, new Point(x, y - 17), 5, 3);
        dc.DrawLine(new Pen(brightGold, 4), new Point(x - 18, y - 12), new Point(x - 24, y - 26));
        dc.DrawLine(new Pen(brightGold, 4), new Point(x + 18, y - 12), new Point(x + 24, y - 26));
        dc.DrawEllipse(red, null, new Point(x - 24, y - 26), 4, 4);
        dc.DrawEllipse(red, null, new Point(x + 24, y - 26), 4, 4);
    }

    private static Geometry Triangle(Point a, Point b, Point c)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(a, true, true);
            context.LineTo(b, true, false);
            context.LineTo(c, true, false);
        }
        geometry.Freeze();
        return geometry;
    }
}
