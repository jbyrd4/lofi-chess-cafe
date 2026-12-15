// The publish check: nothing goes out (Record, Export or Live stream) while a placeholder or an
// asset not verified as human-made is in the session. It names each one so it can be fixed.

namespace ChessLoFi.Core.Sessions;

/// <summary>One asset used by a session, e.g. ("Music", "Rainy Night", false, "human").</summary>
public record AssetUse(string Kind, string Name, bool IsPlaceholder, string AiStatus);

public static class PublishCheck
{
    /// <returns>One line per blocking asset; empty when the session may be published.</returns>
    public static List<string> Problems(IEnumerable<AssetUse> assets)
    {
        var problems = new List<string>();
        foreach (AssetUse asset in assets.DistinctBy(a => (a.Kind, a.Name)))
        {
            if (asset.IsPlaceholder)
                problems.Add($"{asset.Kind} \"{asset.Name}\" is a placeholder.");
            else if (!string.Equals(asset.AiStatus, "human", StringComparison.OrdinalIgnoreCase))
                problems.Add($"{asset.Kind} \"{asset.Name}\" is not verified as human-made (AI status: {asset.AiStatus}).");
        }
        return problems;
    }
}
