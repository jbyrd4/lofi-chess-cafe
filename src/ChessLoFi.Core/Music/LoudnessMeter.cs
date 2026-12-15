// Measures how loud a track sounds, in LUFS, the way YouTube and broadcasters do
// (ITU-R BS.1770-4: "K-weighted", gated integrated loudness).
//
// Why: tracks from different artists are mastered at different levels. Measuring each one
// lets the player turn every track to the same loudness (-14 LUFS by default, YouTube's
// reference level), so nobody reaches for the volume between songs.
//
// The steps, following the standard:
// 1. K-weighting: two filters that mimic how the ear hears (a high-shelf boost, then a high-pass).
// 2. Mean square power in 400 ms blocks, overlapping by 75%.
// 3. Ignore near-silent blocks (below -70 LUFS), then blocks more than 10 LU below the average.
// 4. The average of what is left is the integrated loudness.

namespace ChessLoFi.Core.Music;

public class LoudnessMeter
{
    private readonly int channels;
    private readonly int blockSize;     // samples per channel in 400 ms
    private readonly int stepSize;      // 100 ms: blocks overlap by 75%
    private readonly Biquad[] shelf;
    private readonly Biquad[] highPass;
    private readonly List<double> blockPowers = new();

    // Squared, filtered samples (summed over channels) for the current 100 ms steps.
    private readonly Queue<double> stepSums = new();
    private double currentStepSum;
    private int samplesInStep;

    public LoudnessMeter(int sampleRate, int channels)
    {
        if (sampleRate <= 0 || channels <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "Sample rate and channels must be positive");

        this.channels = channels;
        blockSize = (int)Math.Round(sampleRate * 0.4);
        stepSize = blockSize / 4;
        shelf = Enumerable.Range(0, channels).Select(_ => Biquad.HighShelf(sampleRate)).ToArray();
        highPass = Enumerable.Range(0, channels).Select(_ => Biquad.HighPass(sampleRate)).ToArray();
    }

    /// <summary>Adds interleaved samples (-1 to 1). Call as many times as needed.</summary>
    public void Add(ReadOnlySpan<float> interleaved)
    {
        for (int i = 0; i + channels <= interleaved.Length; i += channels)
        {
            double frameSum = 0;
            for (int c = 0; c < channels; c++)
            {
                double filtered = highPass[c].Process(shelf[c].Process(interleaved[i + c]));
                // Channel weights are 1.0 for left, right and centre; surround channels are rare here.
                frameSum += filtered * filtered;
            }

            currentStepSum += frameSum;
            if (++samplesInStep == stepSize)
                FinishStep();
        }
    }

    private void FinishStep()
    {
        stepSums.Enqueue(currentStepSum);
        currentStepSum = 0;
        samplesInStep = 0;

        if (stepSums.Count == 4)
        {
            blockPowers.Add(stepSums.Sum() / (stepSize * 4));
            stepSums.Dequeue();
        }
    }

    /// <summary>Integrated loudness in LUFS, or negative infinity for silence or very short audio.</summary>
    public double IntegratedLufs()
    {
        var aboveAbsolute = blockPowers.Where(p => Lufs(p) > -70).ToList();
        if (aboveAbsolute.Count == 0)
            return double.NegativeInfinity;

        double relativeGate = Lufs(aboveAbsolute.Average()) - 10;
        var gated = aboveAbsolute.Where(p => Lufs(p) > relativeGate).ToList();
        return Lufs(gated.Average());
    }

    private static double Lufs(double meanSquare) => -0.691 + 10 * Math.Log10(meanSquare);

    /// <summary>Gain in decibels to bring a track to the target, limited so quiet tracks aren't boosted into distortion.</summary>
    public static double GainToTarget(double measuredLufs, double targetLufs, double maxBoostDb = 10)
    {
        if (double.IsInfinity(measuredLufs) || double.IsNaN(measuredLufs))
            return 0;
        return Math.Min(targetLufs - measuredLufs, maxBoostDb);
    }

    /// <summary>
    /// Mono files are played on both speakers, which sounds 3 dB louder than the mono
    /// measurement. Analyzers report loudness "as played", so they call this for mono files.
    /// </summary>
    public static double AsPlayedInStereo(double lufs, int channels) =>
        channels == 1 ? lufs + 10 * Math.Log10(2) : lufs;

    public static double DecibelsToGain(double decibels) => Math.Pow(10, decibels / 20);

    // A standard second-order filter. Coefficients for any sample rate are derived from the
    // analog prototypes in BS.1770 (the same method as libebur128 and pyloudnorm).
    private sealed class Biquad
    {
        private readonly double b0, b1, b2, a1, a2;
        private double x1, x2, y1, y2;

        private Biquad(double b0, double b1, double b2, double a1, double a2)
        {
            (this.b0, this.b1, this.b2, this.a1, this.a2) = (b0, b1, b2, a1, a2);
        }

        public double Process(double x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            (x2, x1, y2, y1) = (x1, x, y1, y);
            return y;
        }

        public static Biquad HighShelf(int sampleRate)
        {
            const double f0 = 1681.974450955533, gainDb = 3.999843853973347, q = 0.7071752369554196;
            double k = Math.Tan(Math.PI * f0 / sampleRate);
            double vh = Math.Pow(10, gainDb / 20);
            double vb = Math.Pow(vh, 0.4996667741545416);
            double a0 = 1 + k / q + k * k;
            return new Biquad(
                (vh + vb * k / q + k * k) / a0,
                2 * (k * k - vh) / a0,
                (vh - vb * k / q + k * k) / a0,
                2 * (k * k - 1) / a0,
                (1 - k / q + k * k) / a0);
        }

        public static Biquad HighPass(int sampleRate)
        {
            const double f0 = 38.13547087602444, q = 0.5003270373238773;
            double k = Math.Tan(Math.PI * f0 / sampleRate);
            double a0 = 1 + k / q + k * k;
            return new Biquad(1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
        }
    }
}
