namespace Sbroenne.WindowsMcp.Assessment;

/// <summary>
/// Adjacent-key lookup for lowercase alphabetic QWERTY substitutions.
/// </summary>
public static class QwertyAdjacency
{
    private static readonly Dictionary<char, char[]> Map = new()
    {
        ['q'] = ['w', 'a', 's'],
        ['w'] = ['q', 'e', 'a', 's', 'd'],
        ['e'] = ['w', 'r', 's', 'd', 'f'],
        ['r'] = ['e', 't', 'd', 'f', 'g'],
        ['t'] = ['r', 'y', 'f', 'g', 'h'],
        ['y'] = ['t', 'u', 'g', 'h', 'j'],
        ['u'] = ['y', 'i', 'h', 'j', 'k'],
        ['i'] = ['u', 'o', 'j', 'k', 'l'],
        ['o'] = ['i', 'p', 'k', 'l'],
        ['p'] = ['o', 'l'],
        ['a'] = ['q', 'w', 's', 'z', 'x'],
        ['s'] = ['q', 'w', 'e', 'a', 'd', 'z', 'x', 'c'],
        ['d'] = ['w', 'e', 'r', 's', 'f', 'x', 'c', 'v'],
        ['f'] = ['e', 'r', 't', 'd', 'g', 'c', 'v', 'b'],
        ['g'] = ['r', 't', 'y', 'f', 'h', 'v', 'b', 'n'],
        ['h'] = ['t', 'y', 'u', 'g', 'j', 'b', 'n', 'm'],
        ['j'] = ['y', 'u', 'i', 'h', 'k', 'n', 'm'],
        ['k'] = ['u', 'i', 'o', 'j', 'l', 'm'],
        ['l'] = ['i', 'o', 'p', 'k'],
        ['z'] = ['a', 's', 'x'],
        ['x'] = ['a', 's', 'd', 'z', 'c'],
        ['c'] = ['s', 'd', 'f', 'x', 'v'],
        ['v'] = ['d', 'f', 'g', 'c', 'b'],
        ['b'] = ['f', 'g', 'h', 'v', 'n'],
        ['n'] = ['g', 'h', 'j', 'b', 'm'],
        ['m'] = ['h', 'j', 'k', 'n']
    };

    /// <summary>
    /// Gets all adjacent substitutions.
    /// </summary>
    public static IReadOnlyDictionary<char, char[]> All => Map;

    /// <summary>
    /// Gets adjacent alphabetic keys for a character.
    /// </summary>
    /// <param name="character">Intended character.</param>
    /// <returns>Adjacent lowercase alphabetic keys.</returns>
    public static IReadOnlyList<char> GetAdjacentLetters(char character)
    {
        var lower = char.ToLowerInvariant(character);
        return Map.TryGetValue(lower, out var adjacent) ? adjacent : [];
    }

    /// <summary>
    /// Checks whether a substitution is alphabetic and physically adjacent on QWERTY.
    /// </summary>
    /// <param name="intended">Intended character.</param>
    /// <param name="actual">Actual wrong character.</param>
    /// <returns>True when the substitution is allowed.</returns>
    public static bool IsAdjacentAlphabeticSubstitution(char intended, char actual)
    {
        if (!char.IsAsciiLetter(intended) || !char.IsAsciiLetter(actual))
        {
            return false;
        }

        var intendedLower = char.ToLowerInvariant(intended);
        var actualLower = char.ToLowerInvariant(actual);
        return intendedLower != actualLower &&
            Map.TryGetValue(intendedLower, out var adjacent) &&
            adjacent.Contains(actualLower);
    }
}
