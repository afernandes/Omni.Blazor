namespace Omni.Blazor.Models;

/// <summary>Hue direction in Oklab, with chroma limited to the sRGB gamut for each tone.</summary>
internal readonly record struct OklchHue(double A, double B, double Chroma)
{
    internal static OklchHue FromHex(string hex)
    {
        var rgb = Convert.FromHexString(hex[1..]);
        var r = Linear(rgb[0]);
        var g = Linear(rgb[1]);
        var b = Linear(rgb[2]);
        var l = Math.Cbrt(.4122214708 * r + .5363325363 * g + .0514459929 * b);
        var m = Math.Cbrt(.2119034982 * r + .6806995451 * g + .1073969566 * b);
        var s = Math.Cbrt(.0883024619 * r + .2817188376 * g + .6299787005 * b);
        var x = 1.9779984951 * l - 2.4285922050 * m + .4505937099 * s;
        var y = .0259040371 * l + .7827717662 * m - .8086757660 * s;
        var chroma = Math.Sqrt(x * x + y * y);
        return chroma < .000001 ? default : new(x / chroma, y / chroma, chroma);
    }

    internal static double Linear(byte channel)
    {
        var value = channel / 255d;
        return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
    }

    internal string Tone(double lightness, double limit)
    {
        static byte Encode(double channel)
        {
            var value = channel <= .0031308 ? 12.92 * channel : 1.055 * Math.Pow(channel, 1 / 2.4) - .055;
            return (byte)Math.Round(Math.Clamp(value, 0, 1) * 255);
        }

        var high = Math.Min(limit, Chroma);
        var low = 0d;
        var rgb = ConvertTone(lightness, high);
        if (!InGamut(rgb))
        {
            // Reduce chroma along the same hue, keeping lightness fixed.
            for (var i = 0; i < 16; i++)
            {
                var mid = (low + high) / 2;
                if (InGamut(ConvertTone(lightness, mid))) low = mid;
                else high = mid;
            }
            rgb = ConvertTone(lightness, low);
        }
        return $"#{Encode(rgb.R):x2}{Encode(rgb.G):x2}{Encode(rgb.B):x2}";
    }

    private static bool InGamut((double R, double G, double B) rgb) =>
        rgb.R is >= 0 and <= 1 && rgb.G is >= 0 and <= 1 && rgb.B is >= 0 and <= 1;

    private (double R, double G, double B) ConvertTone(double lightness, double chroma)
    {
        static double Cube(double n) => n * n * n;
        var x = A * chroma;
        var y = B * chroma;
        var l = Cube(lightness + .3963377774 * x + .2158037573 * y);
        var m = Cube(lightness - .1055613458 * x - .0638541728 * y);
        var s = Cube(lightness - .0894841775 * x - 1.2914855480 * y);
        return (4.0767416621 * l - 3.3077115913 * m + .2309699292 * s,
            -1.2684380046 * l + 2.6097574011 * m - .3413193965 * s,
            -.0041960863 * l - .7034186147 * m + 1.7076147010 * s);
    }
}
