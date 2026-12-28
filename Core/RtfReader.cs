using System.Globalization;
using System.Text;
using System.Runtime.InteropServices;

namespace PDFCombiner.Core;

internal static class RtfReader
{
    private record struct State(bool Skip, int UnicodeCount, Encoding Encoding, DocumentSource.Style Style, string? Alignment);

    public static void Read(string path, DocumentSource output)
    {
        // Preserve byte offsets for binary data and decode raw and escaped bytes together.
        string source = Encoding.Latin1.GetString(File.ReadAllBytes(path));
        if (source.StartsWith("\u00EF\u00BB\u00BF", StringComparison.Ordinal)) source = source[3..];
        if (!source.StartsWith(@"{\rtf", StringComparison.Ordinal)) throw Invalid();
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var state = new State(false, 1, Encoding.GetEncoding(1252), new(11), null);
        var stack = new Stack<State>();
        var bytes = new List<byte>();
        var text = new StringBuilder();
        int pictureDepth = -1;
        bool supportedImage = false;
        double imageWidth = 0, imageHeight = 0;
        var image = new List<byte>();
        int highNibble = -1;
        double width = 595, height = 842, left = 54, right = 54, top = 54, bottom = 54;
        int fallback = 0;
        for (int i = 0; i < source.Length;)
        {
            if ((i & 4095) == 0) output.Token.ThrowIfCancellationRequested();
            char c = source[i++];
            switch (c)
            {
                case '{':
                    stack.Push(state);
                    fallback = 0;
                    continue;
                case '}':
                    if (stack.Count == pictureDepth)
                    {
                        if (supportedImage && image.Count > 0) output.Image(image.ToArray(), imageWidth, imageHeight);
                        pictureDepth = -1;
                        image.Clear();
                    }
                    Flush();
                    if (!stack.TryPop(out state)) throw Invalid();
                    if (stack.Count == 0) return;
                    fallback = 0;
                    continue;
                case '\r': case '\n': continue;
                case '\\':
                    if (i == source.Length) throw Invalid();
                    c = source[i++];
                    if (c == '*') { state.Skip = true; continue; }
                    if (c == '\'')
                    {
                        if (i + 2 > source.Length || !byte.TryParse(source.AsSpan(i, 2), NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture, out byte value)) throw Invalid();
                        c = (char)value;
                        i += 2;
                    }
                    else if (char.IsAsciiLetter(c))
                    {
                        int start = i - 1;
                        while (i < source.Length && char.IsAsciiLetter(source[i])) i++;
                        string control = source[start..i];
                        start = i;
                        if (i < source.Length && source[i] == '-') i++;
                        while (i < source.Length && char.IsAsciiDigit(source[i])) i++;
                        int n = 1;
                        if (start != i && !int.TryParse(source.AsSpan(start, i - start), out n)) throw Invalid();
                        if (i < source.Length && source[i] == ' ') i++;
                        if (control == "bin")
                        {
                            if (n < 0 || n > source.Length - i) throw Invalid();
                            if (stack.Count == pictureDepth && supportedImage)
                                image.AddRange(Encoding.Latin1.GetBytes(source.Substring(i, n)));
                            i += n;
                        }
                        else if (!state.Skip) Control(control, n);
                        continue;
                    }
                    else if (c == '~') c = ' ';
                    else if (c is not ('\\' or '{' or '}')) continue;
                    break;
            }
            if (state.Skip) continue;
            if (pictureDepth >= 0)
            {
                if (!supportedImage || stack.Count != pictureDepth || char.IsWhiteSpace(c)) continue;
                if (!char.IsAsciiHexDigit(c)) throw Invalid();
                int digit = char.IsAsciiDigit(c) ? c - '0' : char.ToUpperInvariant(c) - 'A' + 10;
                if (highNibble < 0) highNibble = digit;
                else
                {
                    image.Add((byte)(highNibble * 16 + digit));
                    highNibble = -1;
                }
                continue;
            }
            if (fallback > 0) fallback--;
            else bytes.Add((byte)c);
        }
        throw Invalid();

        void Decode()
        {
            if (bytes.Count == 0) return;
            text.Append(state.Encoding.GetString(CollectionsMarshal.AsSpan(bytes)));
            bytes.Clear();
        }

        void Flush()
        {
            Decode();
            output.Alignment = state.Alignment;
            output.Text(text.ToString(), state.Style);
            text.Clear();
        }

        void Control(string control, int n)
        {
            switch (control)
            {
                case "fonttbl": case "colortbl": case "stylesheet": case "info": case "generator":
                case "object": case "header": case "footer": case "fldinst":
                case "headerl": case "headerr": case "headerf": case "footerl": case "footerr": case "footerf":
                case "listtable": case "listoverridetable": case "filetbl": case "datastore":
                    state.Skip = true;
                    break;
                case "pict":
                    Flush();
                    pictureDepth = stack.Count;
                    supportedImage = false;
                    imageWidth = imageHeight = 0;
                    highNibble = -1;
                    break;
                case "pngblip": case "jpegblip": supportedImage = true; break;
                case "picwgoal": imageWidth = n / 20d; break;
                case "pichgoal": imageHeight = n / 20d; break;
                case "paperw": width = n / 20d; break;
                case "paperh": height = n / 20d; break;
                case "margl": left = n / 20d; break;
                case "margr": right = n / 20d; break;
                case "margt": top = n / 20d; break;
                case "margb": bottom = n / 20d; break;
                case "ansicpg": Decode(); state.Encoding = Encoding.GetEncoding(n); break;
                case "uc": state.UnicodeCount = n; break;
                case "u": Decode(); text.Append((char)n); fallback = state.UnicodeCount; break;
                case "emdash": Decode(); text.Append('—'); break;
                case "endash": Decode(); text.Append('–'); break;
                case "bullet": Decode(); text.Append('•'); break;
                case "tab": case "cell": bytes.Add(9); break;
                case "par": case "line": case "row": Flush(); output.BreakLine(); break;
                case "page": Flush(); output.PageBreak(); break;
                case "b": Flush(); state.Style = state.Style with { Bold = n != 0 }; break;
                case "i": Flush(); state.Style = state.Style with { Italic = n != 0 }; break;
                case "fs": Flush(); state.Style = state.Style with { Size = n / 2d }; break;
                case "plain": Flush(); state.Style = new(11); break;
                case "qc": state.Alignment = "center"; break;
                case "qr": state.Alignment = "right"; break;
                case "ql": case "pard": state.Alignment = null; break;
            }
            if (control is "paperw" or "paperh" or "margl" or "margr" or "margt" or "margb")
                output.SetPaper(width, height, left, right, top, bottom);
        }
    }

    private static InvalidDataException Invalid() => new(Labels.Current.InvalidDocument);
}
