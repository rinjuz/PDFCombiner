using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace PDFCombiner.Core;

internal sealed class ImageSourceFile(IRandomAccessStream input, BitmapDecoder decoder) : IDisposable
{
    public static async Task<ImageSourceFile> OpenAsync(Stream stream)
    {
        var input = stream.AsRandomAccessStream();
        try
        {
            return new ImageSourceFile(input, await BitmapDecoder.CreateAsync(input));
        }
        catch
        {
            input.Dispose();
            throw;
        }
    }

    public void Dispose() => input.Dispose();

    private bool IsJpeg => decoder.DecoderInformation.CodecId == BitmapDecoder.JpegDecoderId;
    private bool IsTiff => decoder.DecoderInformation.CodecId == BitmapDecoder.TiffDecoderId;
    public int PageCount => IsTiff ? checked((int)decoder.FrameCount) : 1;

    public async Task AppendPageAsync(PdfDocument output, int number)
    {
        var frame = await decoder.GetFrameAsync((uint)(number - 1));
        int orientation = 1;
        if (IsJpeg || IsTiff)
        {
            string query = IsJpeg ? "/app1/ifd/{ushort=274}" : "/ifd/{ushort=274}";
            var properties = await frame.BitmapProperties.GetPropertiesAsync([query]);
            if (properties.TryGetValue(query, out var property) && property.Value is ushort value)
                orientation = value;
        }
        double width = frame.PixelWidth * 72.0 / (frame.DpiX > 0 ? frame.DpiX : 96);
        double height = frame.PixelHeight * 72.0 / (frame.DpiY > 0 ? frame.DpiY : 96);
        double scale = Math.Min(1, 14400 / Math.Max(width, height));
        width *= scale;
        height *= scale;

        var page = output.AddPage();
        bool swap = orientation is >= 5 and <= 8;
        page.Width = XUnit.FromPoint(swap ? height : width);
        page.Height = XUnit.FromPoint(swap ? width : height);

        using var graphics = XGraphics.FromPdfPage(page);
        // Apply EXIF orientation on the PDF page to avoid recompressing JPEGs.
        var transform = orientation switch
        {
            2 => new XMatrix(-1, 0, 0, 1, width, 0),
            3 => new XMatrix(-1, 0, 0, -1, width, height),
            4 => new XMatrix(1, 0, 0, -1, 0, height),
            5 => new XMatrix(0, 1, 1, 0, 0, 0),
            6 => new XMatrix(0, 1, -1, 0, height, 0),
            7 => new XMatrix(0, -1, -1, 0, height, width),
            8 => new XMatrix(0, -1, 1, 0, 0, width),
            _ => XMatrix.Identity
        };
        graphics.MultiplyTransform(transform);
        using var data = IsJpeg ? input.AsStreamForRead() : await EncodePngAsync(frame);
        data.Position = 0;
        using var image = XImage.FromStream(data);
        graphics.DrawImage(image, 0, 0, width, height);
    }

    private static async Task<Stream> EncodePngAsync(BitmapFrame frame)
    {
        var pixels = await frame.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
            new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
        using var buffer = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, buffer);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, frame.PixelWidth,
            frame.PixelHeight, 96, 96, pixels.DetachPixelData());
        await encoder.FlushAsync();
        return buffer.CloneStream().AsStreamForRead();
    }
}
