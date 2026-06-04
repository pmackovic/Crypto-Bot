using System.Globalization;

namespace CryptoBot.Strategies;

/// <summary>
/// The runtime values for a strategy's parameters, parsed from its stored JSON.
/// Lookups fall back to the parameter's declared default and are clamped to its [Min, Max] range,
/// so a strategy never has to defensively validate user input.
/// </summary>
public sealed class StrategyParameters
{
    private readonly IReadOnlyDictionary<string, string> _values;

    public StrategyParameters(IReadOnlyDictionary<string, string> values) => _values = values;

    public decimal GetDecimal(StrategyParameterInfo info)
    {
        if (_values.TryGetValue(info.Key, out var raw)
            && decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            return Math.Clamp(parsed, info.Min, info.Max);
        }
        return info.Default;
    }

    public int GetInt(StrategyParameterInfo info) => (int)Math.Round(GetDecimal(info));
}
