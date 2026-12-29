using System.Runtime.CompilerServices;
using System.Text;

namespace Searchus.Internal;

/// <summary>Character classes for fzf bonus scoring. The order matters: word classes come after <see cref="NonWord"/>.</summary>
internal enum CharClass
{
    White,
    NonWord,
    Delimiter,
    Lower,
    Upper,
    Letter,
    Number,
}

/// <summary>Character classification and normalization (case, diacritics). Every mapping is one char to one char, so positions stay valid.</summary>
internal static class CharText
{
    private const string DELIMITERS = "/\\,:;|";
    private const int LATIN_END = 0x250;
    private const int LATIN_ADDITIONAL_START = 0x1E00;
    private const int LATIN_ADDITIONAL_END = 0x1F00;

    private static readonly CharClass[] AsciiClasses = BuildAsciiClasses();
    private static readonly char[] LatinFold = BuildFold(0, LATIN_END);
    private static readonly char[] LatinAdditionalFold = BuildFold(LATIN_ADDITIONAL_START, LATIN_ADDITIONAL_END);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CharClass ClassOf(char c)
    {
        return c < 128 ? AsciiClasses[c] : ClassOfNonAscii(c);
    }

    private static CharClass ClassOfNonAscii(char c)
    {
        if (char.IsLower(c))
        {
            return CharClass.Lower;
        }

        if (char.IsUpper(c))
        {
            return CharClass.Upper;
        }

        if (char.IsLetter(c))
        {
            return CharClass.Letter;
        }

        if (char.IsDigit(c))
        {
            return CharClass.Number;
        }

        return char.IsWhiteSpace(c) ? CharClass.White : CharClass.NonWord;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static char Normalize(char c, bool caseSensitive, bool fold)
    {
        if (c < 128)
        {
            return !caseSensitive && c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;
        }

        return NormalizeNonAscii(c, caseSensitive, fold);
    }

    private static char NormalizeNonAscii(char c, bool caseSensitive, bool fold)
    {
        if (!caseSensitive)
        {
            c = char.ToLowerInvariant(c);
        }

        if (!fold)
        {
            return c;
        }

        // 'İ' has no one-char lowercase form: it becomes an ASCII letter only here, still in upper case.
        c = Fold(c);
        return caseSensitive ? c : char.ToLowerInvariant(c);
    }

    public static string Normalize(string s, bool caseSensitive, bool fold)
    {
        var chars = new char[s.Length];
        for (var i = 0; i < s.Length; i++)
        {
            chars[i] = Normalize(s[i], caseSensitive, fold);
        }

        return new string(chars);
    }

    /// <summary>Removes diacritics from Latin letters (ą to a, ė to e, ł to l) and maps ё to е.</summary>
    public static char Fold(char c)
    {
        if (c < LATIN_END)
        {
            return LatinFold[c];
        }

        if (c is >= (char)LATIN_ADDITIONAL_START and < (char)LATIN_ADDITIONAL_END)
        {
            return LatinAdditionalFold[c - LATIN_ADDITIONAL_START];
        }

        return c switch
        {
            'ё' => 'е',
            'Ё' => 'Е',
            _ => c,
        };
    }

    private static CharClass[] BuildAsciiClasses()
    {
        var classes = new CharClass[128];
        for (var i = 0; i < 128; i++)
        {
            var c = (char)i;
            classes[i] = c switch
            {
                >= 'a' and <= 'z' => CharClass.Lower,
                >= 'A' and <= 'Z' => CharClass.Upper,
                >= '0' and <= '9' => CharClass.Number,
                ' ' or '\t' or '\n' or '\v' or '\f' or '\r' => CharClass.White,
                _ when DELIMITERS.IndexOf(c) >= 0 => CharClass.Delimiter,
                _ => CharClass.NonWord,
            };
        }

        return classes;
    }

    private static char[] BuildFold(int start, int end)
    {
        var table = new char[end - start];
        for (var i = start; i < end; i++)
        {
            var c = (char)i;
            var decomposed = c.ToString().Normalize(NormalizationForm.FormD);
            table[i - start] = decomposed.Length > 0 && decomposed[0] < 128 && char.IsLetter(decomposed[0]) ? decomposed[0] : c;
        }

        // Letters without a canonical decomposition.
        Set(table, start, 'Ł', 'L');
        Set(table, start, 'ł', 'l');
        Set(table, start, 'Đ', 'D');
        Set(table, start, 'đ', 'd');
        Set(table, start, 'Ø', 'O');
        Set(table, start, 'ø', 'o');
        Set(table, start, 'Ħ', 'H');
        Set(table, start, 'ħ', 'h');
        Set(table, start, 'ı', 'i');
        Set(table, start, 'Ŧ', 'T');
        Set(table, start, 'ŧ', 't');
        return table;
    }

    private static void Set(char[] table, int start, char from, char to)
    {
        var i = from - start;
        if (i >= 0 && i < table.Length)
        {
            table[i] = to;
        }
    }
}
