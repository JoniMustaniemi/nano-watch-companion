using System.Drawing;
using System.IO;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace NanoWatch.App.Assets;

internal static class TrayIconFactory
{
    private static readonly Color Bg = Color.FromArgb(255, 16, 24, 32);
    private static readonly Color Teal = Color.FromArgb(255, 46, 230, 218);
    private static readonly Color TealDim = Color.FromArgb(255, 91, 255, 232);

    public static Icon Create()
    {
        using var stream = new MemoryStream();
        var png32 = EncodePng(Draw(32));
        var png16 = EncodePng(Draw(16));
        WriteIco(stream, png32, png16);
        stream.Position = 0;
        return new Icon(stream);
    }

    private static Bitmap Draw(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        var pad = Math.Max(1, size / 16f);
        var r = size - pad * 2;
        using (var path = RoundedRect(pad, pad, r, r, size * 0.22f))
        using (var fill = new SolidBrush(Bg))
        {
            g.FillPath(fill, path);
        }

        using (var framePen = new Pen(Teal, Math.Max(1f, size / 16f)))
        {
            DrawCornerBrackets(g, framePen, pad, pad, r, r, size * 0.22f);
        }

        var cx = size / 2f;
        var cy = size / 2f;
        var ring = size * 0.26f;
        using (var ringPen = new Pen(Teal, Math.Max(1f, size / 18f)))
        {
            g.DrawEllipse(ringPen, cx - ring, cy - ring, ring * 2, ring * 2);
        }

        using (var sweepPen = new Pen(TealDim, Math.Max(1f, size / 20f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawArc(sweepPen, cx - ring * 1.1f, cy - ring * 1.1f, ring * 2.2f, ring * 2.2f, -55, 110);
        }

        var dot = Math.Max(2f, size / 10f);
        using (var dotBrush = new SolidBrush(TealDim))
        {
            g.FillEllipse(dotBrush, cx - dot / 2, cy - dot / 2, dot, dot);
        }

        return bmp;
    }

    private static void DrawCornerBrackets(Graphics g, Pen pen, float x, float y, float w, float h, float inset)
    {
        var leg = Math.Min(w, h) * 0.22f;
        // top-left
        g.DrawLine(pen, x, y + leg, x, y);
        g.DrawLine(pen, x, y, x + leg, y);
        // top-right
        g.DrawLine(pen, x + w - leg, y, x + w, y);
        g.DrawLine(pen, x + w, y, x + w, y + leg);
        // bottom-left
        g.DrawLine(pen, x, y + h - leg, x, y + h);
        g.DrawLine(pen, x, y + h, x + leg, y + h);
        // bottom-right
        g.DrawLine(pen, x + w - leg, y + h, x + w, y + h);
        g.DrawLine(pen, x + w, y + h - leg, x + w, y + h);
        _ = inset;
    }

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static byte[] EncodePng(Bitmap bitmap)
    {
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        bitmap.Dispose();
        return ms.ToArray();
    }

    private static void WriteIco(Stream stream, byte[] png32, byte[] png16)
    {
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)2);

        const int headerSize = 6;
        const int entrySize = 16;
        var offset32 = headerSize + entrySize * 2;
        var offset16 = offset32 + png32.Length;

        WriteIcoDirectoryEntry(writer, 32, png32.Length, offset32);
        WriteIcoDirectoryEntry(writer, 16, png16.Length, offset16);

        writer.Write(png32);
        writer.Write(png16);
    }

    private static void WriteIcoDirectoryEntry(BinaryWriter writer, int size, int bytesLength, int offset)
    {
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(bytesLength);
        writer.Write(offset);
    }
}