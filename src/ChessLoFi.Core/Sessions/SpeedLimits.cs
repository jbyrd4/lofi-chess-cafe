// The slider ranges from the design doc, and the logarithmic slider math.

namespace ChessLoFi.Core.Sessions;

public static class SpeedLimits
{
    /// <summary>Slowest: one move every 30 seconds.</summary>
    public const double MaxSecondsPerMove = 30;

    /// <summary>Fastest: ten moves a second.</summary>
    public const double MinSecondsPerMove = 0.1;

    public const double MinLengthSeconds = 10;
    public const double MaxLengthSeconds = 24 * 3600;

    // The length slider gives equal space to 10 s-1 min, 1-10 min, 10 min-1 h and 1-24 h.
    private static readonly double[] LengthStops = [10, 60, 600, 3600, 24 * 3600];

    /// <summary>Slider position 0..1 to a length in seconds.</summary>
    public static double LengthFromSlider(double position)
    {
        position = Math.Clamp(position, 0, 1);
        int segment = Math.Min(3, (int)(position * 4));
        double within = position * 4 - segment;
        double from = LengthStops[segment], to = LengthStops[segment + 1];
        return from * Math.Pow(to / from, within);
    }

    public static double SliderFromLength(double seconds)
    {
        seconds = Math.Clamp(seconds, MinLengthSeconds, MaxLengthSeconds);
        int segment = 0;
        while (segment < 3 && seconds > LengthStops[segment + 1])
            segment++;
        double from = LengthStops[segment], to = LengthStops[segment + 1];
        return (segment + Math.Log(seconds / from) / Math.Log(to / from)) / 4;
    }

    /// <summary>Slider position 0..1 (slow to fast) to seconds per move.</summary>
    public static double SpeedFromSlider(double position) =>
        MaxSecondsPerMove * Math.Pow(MinSecondsPerMove / MaxSecondsPerMove, Math.Clamp(position, 0, 1));

    public static double SliderFromSpeed(double secondsPerMove) =>
        Math.Log(Math.Clamp(secondsPerMove, MinSecondsPerMove, MaxSecondsPerMove) / MaxSecondsPerMove)
        / Math.Log(MinSecondsPerMove / MaxSecondsPerMove);

    /// <summary>"2 s per move · 0.5 moves/s" or "10 moves/s".</summary>
    public static string SpeedText(double secondsPerMove) => secondsPerMove >= 1
        ? $"{secondsPerMove:0.#} s per move  ·  {1 / secondsPerMove:0.##} moves/s"
        : $"{1 / secondsPerMove:0.#} moves/s  ·  {secondsPerMove:0.##} s per move";

    /// <summary>"1:05:00", "4:30" or "0:10".</summary>
    public static string LengthText(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Round(seconds));
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{(int)time.TotalMinutes}:{time:ss}";
    }

    /// <summary>Reads "2:00:00", "4:30", "90" (seconds), "2h", "45m" or "1h30m". Null if unreadable.</summary>
    public static double? ParseLength(string text)
    {
        text = text.Trim().ToLowerInvariant().Replace(" ", "");
        if (text.Length == 0)
            return null;

        if (text.Contains(':'))
        {
            string[] parts = text.Split(':');
            double total = 0;
            foreach (string part in parts)
            {
                if (!int.TryParse(part, out int value) || value < 0)
                    return null;
                total = total * 60 + value;
            }
            return total;
        }

        if (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double plain))
            return plain;

        double sum = 0;
        string number = "";
        foreach (char c in text)
        {
            if (char.IsDigit(c) || c == '.')
            {
                number += c;
                continue;
            }
            if (!double.TryParse(number, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value))
                return null;
            sum += c switch { 'h' => value * 3600, 'm' => value * 60, 's' => value, _ => double.NaN };
            number = "";
        }
        return number.Length == 0 && !double.IsNaN(sum) ? sum : null;
    }
}
