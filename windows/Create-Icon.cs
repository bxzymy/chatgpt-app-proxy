using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class CreateIcon
{
    // The old drawings remain available only through --candidates for historical
    // comparisons. Production icons always come from the user-provided logo.
    private const float Box = 100F;

    [STAThread]
    private static int Main(string[] arguments)
    {
        try
        {
            if (arguments.Length >= 2 && arguments[0] == "--candidates")
            {
                Candidates(arguments[1]);
                return 0;
            }
            if (arguments.Length < 1) return 2;
            WriteLogo(arguments[0], arguments.Length >= 2 ? arguments[1] : Path.Combine(Environment.CurrentDirectory, "logo.png"), arguments.Length >= 3 ? arguments[2] : null);
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
    }

    private static readonly int[] Sizes = { 16, 20, 24, 32, 48, 64, 256 };
    private static readonly string[] Keys = { "select", "exit", "flat", "gate", "link", "route" };
    private static readonly string[] Names = { "A 选路", "B1 竖窗口出口", "B2 横窗口出口", "B3 穿窗出口", "C 双节点", "E 折线路径" };

    // ---------------------------------------------------------------- designs

    private static void Paint(Graphics g, string key, int size)
    {
        bool small = size <= 24;
        float edge = small ? 0F : 2F;
        float radius = small ? 22F : 20F;
        using (var tile = RoundRect(edge, edge, Box - edge * 2, Box - edge * 2, radius))
        {
            using (var fill = new SolidBrush(Color.FromArgb(255, 251, 252, 254))) g.FillPath(fill, tile);
            if (!small)
                using (var pen = new Pen(Color.FromArgb(255, 226, 232, 241), 100F / size))
                    g.DrawPath(pen, tile);
        }

        Color blue = Color.FromArgb(255, 37, 99, 235);
        Color deep = Color.FromArgb(255, 29, 78, 216);
        Color quiet = Color.FromArgb(small ? 255 : 140, 37, 99, 235);

        switch (key)
        {
            case "select":
                Line(g, size, 17, 50, 41, 50, 10, deep);
                Line(g, size, 41, 50, 69, 29, 10, deep);
                Line(g, size, 41, 50, 67, 71, 5, quiet);
                Dot(g, size, 75, 26, 6, deep);
                break;
            case "exit":
                using (var frame = RoundRect(20, 26, 36, 48, 9))
                using (var pen = new Pen(blue, W(8, size))) g.DrawPath(pen, frame);
                Line(g, size, 56, 50, 74, 50, 8, deep);
                Arrow(g, size, 84, 50, 11, deep);
                break;
            case "flat":
                using (var frame = RoundRect(16, 32, 36, 36, 8))
                using (var pen = new Pen(blue, W(8.5F, size))) g.DrawPath(pen, frame);
                Line(g, size, 56, 50, 70, 50, 8.5F, deep);
                Arrow(g, size, 84, 50, 11, deep);
                break;
            case "gate":
                using (var frame = RoundRect(22, 33, 40, 34, 7))
                using (var pen = new Pen(blue, W(8.5F, size))) g.DrawPath(pen, frame);
                using (var eraser = new SolidBrush(Color.FromArgb(255, 251, 252, 254)))
                    g.FillRectangle(eraser, 52, 45, 12, 10);
                Line(g, size, 54, 50, 74, 50, 8.5F, deep);
                Arrow(g, size, 86, 50, 11, deep);
                break;
            case "link":
                Dot(g, size, 32, 50, 16, deep);
                using (var ring = new GraphicsPath())
                {
                    ring.AddEllipse(x: 66 - 13, y: 50 - 13, width: 26, height: 26);
                    using (var pen = new Pen(blue, W(7, size))) g.DrawPath(pen, ring);
                }
                Line(g, size, 46, 50, 55, 50, 7, blue);
                break;
            case "list":
                Line(g, size, 25, 32, 76, 32, 10, deep);
                Line(g, size, 25, 62, 58, 62, 10, quiet);
                Line(g, size, 25, 32, 25, 62, 7, blue);
                break;
            case "route":
                Line(g, size, 26, 22, 26, 63, 10, blue);
                Line(g, size, 26, 63, 60, 63, 10, blue);
                Dot(g, size, 72, 63, 7, deep);
                break;
            default:
                Line(g, size, 22, 29, 22, 71, 7, blue);
                Line(g, size, 22, 38, 60, 38, 10, deep);
                Arrow(g, size, 70, 38, 10, deep);
                Line(g, size, 22, 64, 52, 64, 8, quiet);
                break;
        }
    }

    // ---------------------------------------------------------------- helpers

    // Pixel-aligned stroke width expressed back in design units.
    private static float W(float units, int size)
    {
        if (size > 32) return units;
        float pixels = Math.Max(1F, (float)Math.Round(units * size / Box));
        return pixels * Box / size;
    }

    private static void Line(Graphics g, int size, float x1, float y1, float x2, float y2, float width, Color color)
    {
        using (var pen = new Pen(color, W(width, size)))
        {
            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
            g.DrawLine(pen, x1, y1, x2, y2);
        }
    }

    private static void Dot(Graphics g, int size, float x, float y, float radius, Color color)
    {
        using (var brush = new SolidBrush(color)) g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
    }

    private static void Arrow(Graphics g, int size, float x, float y, float reach, Color color)
    {
        float head = reach * 0.62F;
        using (var brush = new SolidBrush(color))
            g.FillPolygon(brush, new[]
            {
                new PointF(x + head, y),
                new PointF(x - head * 0.55F, y - head),
                new PointF(x - head * 0.55F, y + head)
            });
    }

    private static GraphicsPath RoundRect(float x, float y, float width, float height, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + width - d, y, d, d, 270, 90);
        path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
        path.AddArc(x, y + height - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Bitmap Render(int size, string key)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = size <= 24 ? PixelOffsetMode.Half : PixelOffsetMode.Default;
            g.ScaleTransform(size / Box, size / Box);
            Paint(g, key, size);
        }
        return bitmap;
    }

    // ---------------------------------------------------------------- output

    private static Bitmap RenderLogo(Image source, int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var attributes = new ImageAttributes())
        {
            graphics.Clear(Color.Transparent);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            float scale = Math.Min((float)size / source.Width, (float)size / source.Height);
            int width = Math.Max(1, (int)Math.Round(source.Width * scale)), height = Math.Max(1, (int)Math.Round(source.Height * scale));
            graphics.DrawImage(source, new Rectangle((size - width) / 2, (size - height) / 2, width, height), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
        }
        return bitmap;
    }

    private static void WriteLogo(string path, string sourcePath, string previewDirectory)
    {
        var images = new List<Bitmap>();
        try
        {
            // Render each ICO entry directly from the original PNG, never from
            // another icon size, and preserve the supplied artwork/background.
            using (var source = Image.FromFile(sourcePath))
                foreach (int size in Sizes) images.Add(RenderLogo(source, size));
            using (var stream = File.Create(path)) WriteIcon(stream, images);
            if (previewDirectory != null)
            {
                Directory.CreateDirectory(previewDirectory);
                foreach (var image in images) image.Save(Path.Combine(previewDirectory, "logo-" + image.Width + ".png"), ImageFormat.Png);
            }
        }
        finally { foreach (var image in images) image.Dispose(); }
    }

    private static void WriteIcon(Stream stream, List<Bitmap> images)
    {
        var payload = new List<byte[]>();
        foreach (var image in images) payload.Add(image.Width >= 256 ? Png(image) : Dib(image));
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)images.Count);
            int offset = 6 + 16 * images.Count;
            for (int index = 0; index < images.Count; index++)
            {
                var image = images[index];
                writer.Write((byte)(image.Width >= 256 ? 0 : image.Width));
                writer.Write((byte)(image.Height >= 256 ? 0 : image.Height));
                writer.Write((byte)0); writer.Write((byte)0);
                writer.Write((ushort)1); writer.Write((ushort)32);
                writer.Write(payload[index].Length); writer.Write(offset);
                offset += payload[index].Length;
            }
            foreach (var bytes in payload) writer.Write(bytes);
        }
    }

    private static byte[] Png(Bitmap bitmap)
    {
        using (var memory = new MemoryStream()) { bitmap.Save(memory, ImageFormat.Png); return memory.ToArray(); }
    }

    private static byte[] Dib(Bitmap bitmap)
    {
        int width = bitmap.Width, height = bitmap.Height, maskStride = ((width + 31) / 32) * 4;
        using (var memory = new MemoryStream())
        using (var writer = new BinaryWriter(memory))
        {
            writer.Write(40); writer.Write(width); writer.Write(height * 2);
            writer.Write((ushort)1); writer.Write((ushort)32);
            writer.Write(0); writer.Write(width * height * 4);
            writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
            for (int y = height - 1; y >= 0; y--)
                for (int x = 0; x < width; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    writer.Write(pixel.B); writer.Write(pixel.G); writer.Write(pixel.R); writer.Write(pixel.A);
                }
            writer.Write(new byte[maskStride * height]);
            writer.Flush();
            return memory.ToArray();
        }
    }

    private static void Candidates(string directory)
    {
        Directory.CreateDirectory(directory);
        int[] sheetSizes = { 16, 20, 24, 32, 48, 64 };
        foreach (var theme in new[] { "light", "dark" })
        {
            Color background = theme == "light" ? Color.FromArgb(243, 243, 243) : Color.FromArgb(32, 32, 32);
            Color label = theme == "light" ? Color.FromArgb(70, 70, 70) : Color.FromArgb(200, 200, 200);
            int width = 150, height = 96;
            foreach (int size in sheetSizes) width += size + 26;
            using (var sheet = new Bitmap(width, height * Keys.Length, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(sheet))
            using (var font = new Font("Segoe UI", 10F))
            using (var brush = new SolidBrush(label))
            {
                g.Clear(background); g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int row = 0; row < Keys.Length; row++)
                {
                    int top = row * height;
                    g.DrawString(Names[row], font, brush, 16, top + height / 2 - 10);
                    int x = 150;
                    foreach (int size in sheetSizes)
                    {
                        using (var icon = Render(size, Keys[row]))
                            g.DrawImageUnscaled(icon, x, top + (height - size) / 2);
                        x += size + 26;
                    }
                }
                sheet.Save(Path.Combine(directory, "candidates-" + theme + ".png"), ImageFormat.Png);
            }
        }
        const int cell = 200, pad = 120;
        int[] zooms = { 12, 8, 6 };
        int[] zoomSizes = { 16, 24, 32 };
        using (var sheet = new Bitmap(pad + cell * 3, cell * Keys.Length, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(sheet))
        using (var font = new Font("Segoe UI", 10F))
        using (var brush = new SolidBrush(Color.FromArgb(70, 70, 70)))
        {
            g.Clear(Color.FromArgb(243, 243, 243));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            for (int row = 0; row < Keys.Length; row++)
            {
                g.DrawString(Names[row], font, brush, 16, row * cell + 14);
                for (int column = 0; column < 3; column++)
                {
                    int size = zoomSizes[column], drawn = size * zooms[column];
                    using (var icon = Render(size, Keys[row]))
                        g.DrawImage(icon, new Rectangle(pad + column * cell, row * cell, drawn, drawn), 0, 0, size, size, GraphicsUnit.Pixel);
                }
            }
            sheet.Save(Path.Combine(directory, "candidates-zoom.png"), ImageFormat.Png);
        }
    }
}
