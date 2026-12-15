// Port of the fuzzy matching algorithms of fzf (src/algo/algo.go):
// https://github.com/junegunn/fzf
// Copyright (c) 2013-2024 Junegunn Choi. Licensed under the MIT License.
// Adapted for .NET by vdasus: UTF-16 text, diacritic folding, '\' as a path delimiter.

namespace Searchus.Internal;

/// <summary>Scoring matcher for one pattern term against one text (fzf FuzzyMatchV2, with V1 as fallback).</summary>
internal static class FzfAlgorithm
{
    private const int SCORE_MATCH = 16;
    private const int SCORE_GAP_START = -3;
    private const int SCORE_GAP_EXTENSION = -1;

    // A boundary bonus: the character follows a non-word character.
    private const int BONUS_BOUNDARY = SCORE_MATCH / 2;

    // Matching a non-word character itself.
    private const int BONUS_NON_WORD = SCORE_MATCH / 2;

    // Lower-to-upper (camelCase) or letter-to-digit transition.
    private const int BONUS_CAMEL123 = BONUS_BOUNDARY + SCORE_GAP_EXTENSION;

    // Minimum bonus for each character of a consecutive chunk.
    private const int BONUS_CONSECUTIVE = -(SCORE_GAP_START + SCORE_GAP_EXTENSION);

    private const int BONUS_FIRST_CHAR_MULTIPLIER = 2;
    private const int BONUS_BOUNDARY_WHITE = BONUS_BOUNDARY + 2;
    private const int BONUS_BOUNDARY_DELIMITER = BONUS_BOUNDARY + 1;

    // Above this many score-matrix cells, fall back to the greedy V1 algorithm (fzf: slab size).
    private const int MAX_MATRIX_CELLS = 100 * 1024;

    private const int CLASS_COUNT = (int)CharClass.Number + 1;

    // Bonus by [previous class * CLASS_COUNT + class].
    private static readonly int[] BonusMatrix = BuildBonusMatrix();

    [ThreadStatic] private static Buffers? _buffers;

    /// <summary>
    /// Matches <paramref name="pattern"/> (already normalized with <see cref="CharText.Normalize(string, bool, bool)"/>)
    /// against <paramref name="text"/>. Adds matched positions to <paramref name="positions"/> in ascending order when given.
    /// </summary>
    public static bool Match(string text, string pattern, bool caseSensitive, bool fold, out int score, List<int>? positions)
    {
        score = 0;
        var m = pattern.Length;
        if (m == 0)
        {
            return true;
        }

        var n = text.Length;
        if (m > n)
        {
            return false;
        }

        // Phase 1: find the window that can hold a match.
        int firstIdx, lastIdx, maxIdx;
#if NET8_0_OR_GREATER
        if (!(System.Text.Ascii.IsValid(text.AsSpan()) && System.Text.Ascii.IsValid(pattern.AsSpan())
                ? FindWindowAscii(text, pattern, caseSensitive, out firstIdx, out lastIdx, out maxIdx)
                : FindWindow(text, pattern, caseSensitive, fold, out firstIdx, out lastIdx, out maxIdx)))
        {
            return false;
        }
#else
        if (!FindWindow(text, pattern, caseSensitive, fold, out firstIdx, out lastIdx, out maxIdx))
        {
            return false;
        }
#endif

        // One character before the first match, so that its class sets the right bonus.
        var minIdx = firstIdx > 0 ? firstIdx - 1 : 0;
        var width = maxIdx - minIdx;
        if ((long)width * m > MAX_MATRIX_CELLS)
        {
            return MatchV1(text, pattern, caseSensitive, fold, out score, positions);
        }

        return MatchV2(text, pattern, caseSensitive, fold, minIdx, maxIdx, out score, positions);
    }

    private static bool FindWindow(string text, string pattern, bool caseSensitive, bool fold, out int firstIdx, out int lastIdx, out int maxIdx)
    {
        var m = pattern.Length;
        var n = text.Length;
        int pidx = 0;
        firstIdx = lastIdx = maxIdx = 0;
        for (var i = 0; i < n && pidx < m; i++)
        {
            if (CharText.Normalize(text[i], caseSensitive, fold) == pattern[pidx])
            {
                if (pidx == 0)
                {
                    firstIdx = i;
                }

                lastIdx = i;
                pidx++;
            }
        }

        if (pidx < m)
        {
            return false;
        }

        var lastChar = pattern[m - 1];
        maxIdx = lastIdx + 1;
        for (var i = n - 1; i > lastIdx; i--)
        {
            if (CharText.Normalize(text[i], caseSensitive, fold) == lastChar)
            {
                maxIdx = i + 1;
                break;
            }
        }

        return true;
    }

#if NET8_0_OR_GREATER
    // ASCII text and pattern: vectorized search; diacritic folding cannot apply.
    private static bool FindWindowAscii(string text, string pattern, bool caseSensitive, out int firstIdx, out int lastIdx, out int maxIdx)
    {
        var span = text.AsSpan();
        firstIdx = lastIdx = maxIdx = 0;
        var pos = 0;
        for (var pidx = 0; pidx < pattern.Length; pidx++)
        {
            var c = pattern[pidx];
            var rest = span.Slice(pos);
            var found = !caseSensitive && c is >= 'a' and <= 'z' ? rest.IndexOfAny(c, (char)(c - 32)) : rest.IndexOf(c);
            if (found < 0)
            {
                return false;
            }

            if (pidx == 0)
            {
                firstIdx = pos + found;
            }

            lastIdx = pos + found;
            pos = lastIdx + 1;
        }

        var last = pattern[pattern.Length - 1];
        var tail = span.Slice(lastIdx + 1);
        var lastFound = !caseSensitive && last is >= 'a' and <= 'z' ? tail.LastIndexOfAny(last, (char)(last - 32)) : tail.LastIndexOf(last);
        maxIdx = lastFound < 0 ? lastIdx + 1 : lastIdx + 1 + lastFound + 1;
        return true;
    }
#endif

    private static bool MatchV2(string text, string pattern, bool caseSensitive, bool fold, int minIdx, int maxIdx, out int score, List<int>? positions)
    {
        var m = pattern.Length;
        var n = maxIdx - minIdx;
        var buf = _buffers ??= new Buffers();
        buf.EnsureRow(n, m);
        var h0 = buf.H0;
        var c0 = buf.C0;
        var b = buf.B;
        var t = buf.T;
        var f = buf.F;

        // Phase 2: bonus for each position, first occurrence of each pattern character, first row of the matrix.
        int maxScore = 0, maxScorePos = 0;
        int pidx = 0, lastIdx = 0;
        char pchar0 = pattern[0], pchar = pattern[0];
        var prevH0 = 0;
        var prevClass = CharClass.White;
        var inGap = false;
        for (var off = 0; off < n; off++)
        {
            var orig = text[minIdx + off];
            var cls = CharText.ClassOf(orig);
            var ch = CharText.Normalize(orig, caseSensitive, fold);
            t[off] = ch;
            var bonus = BonusMatrix[((int)prevClass * CLASS_COUNT) + (int)cls];
            b[off] = bonus;
            prevClass = cls;

            if (ch == pchar)
            {
                if (pidx < m)
                {
                    f[pidx] = off;
                    pidx++;
                    pchar = pattern[Math.Min(pidx, m - 1)];
                }

                lastIdx = off;
            }

            if (ch == pchar0)
            {
                var s = SCORE_MATCH + bonus * BONUS_FIRST_CHAR_MULTIPLIER;
                h0[off] = s;
                c0[off] = 1;
                if (m == 1 && s > maxScore)
                {
                    maxScore = s;
                    maxScorePos = off;
                    if (bonus >= BONUS_BOUNDARY)
                    {
                        break;
                    }
                }

                inGap = false;
            }
            else
            {
                h0[off] = Math.Max(prevH0 + (inGap ? SCORE_GAP_EXTENSION : SCORE_GAP_START), 0);
                c0[off] = 0;
                inGap = true;
            }

            prevH0 = h0[off];
        }

        if (pidx != m)
        {
            score = 0;
            return false;
        }

        if (m == 1)
        {
            score = maxScore;
            positions?.Add(minIdx + maxScorePos);
            return true;
        }

        // Phase 3: fill the score matrix H and the consecutive-chunk matrix C. No omission allowed.
        var f0 = f[0];
        var width = lastIdx - f0 + 1;
        buf.EnsureMatrix(width * m);
        var h = buf.H;
        var c = buf.C;
        if (positions is not null)
        {
            // The backtrace may look at cells left of a row's first possible match; scoring never reads them.
            Array.Clear(h, 0, width * m);
            Array.Clear(c, 0, width * m);
        }

        Array.Copy(h0, f0, h, 0, width);
        Array.Copy(c0, f0, c, 0, width);

        for (var pi = 1; pi < m; pi++)
        {
            var fi = f[pi];
            var pc = pattern[pi];
            var row = pi * width;
            var gap = false;
            h[row + fi - f0 - 1] = 0;
            for (var col = fi; col <= lastIdx; col++)
            {
                var j0 = col - f0;
                int s1 = 0, consecutive = 0;
                var s2 = h[row + j0 - 1] + (gap ? SCORE_GAP_EXTENSION : SCORE_GAP_START);

                if (pc == t[col])
                {
                    s1 = h[row - width + j0 - 1] + SCORE_MATCH;
                    var bonus = b[col];
                    consecutive = c[row - width + j0 - 1] + 1;
                    if (consecutive > 1)
                    {
                        var fb = b[col - consecutive + 1];

                        // Break the consecutive chunk at a stronger boundary.
                        if (bonus >= BONUS_BOUNDARY && bonus > fb)
                        {
                            consecutive = 1;
                        }
                        else
                        {
                            bonus = Math.Max(bonus, Math.Max(BONUS_CONSECUTIVE, fb));
                        }
                    }

                    if (s1 + bonus < s2)
                    {
                        s1 += b[col];
                        consecutive = 0;
                    }
                    else
                    {
                        s1 += bonus;
                    }
                }

                c[row + j0] = consecutive;
                gap = s1 < s2;
                var cell = Math.Max(Math.Max(s1, s2), 0);
                if (pi == m - 1 && cell > maxScore)
                {
                    maxScore = cell;
                    maxScorePos = col;
                }

                h[row + j0] = cell;
            }
        }

        score = maxScore;
        if (positions is null)
        {
            return true;
        }

        // Phase 4: backtrace to find the matched positions.
        var start = positions.Count;
        var cells = width * m;
        var ii = m - 1;
        var j = maxScorePos;
        var preferMatch = true;
        while (true)
        {
            var rowI = ii * width;
            var jj = j - f0;
            var sc = h[rowI + jj];
            int sDiag = 0, sLeft = 0;
            if (ii > 0 && j >= f[ii])
            {
                sDiag = h[rowI - width + jj - 1];
            }

            if (j > f[ii])
            {
                sLeft = h[rowI + jj - 1];
            }

            if (sc > sDiag && (sc > sLeft || (sc == sLeft && preferMatch)))
            {
                positions.Add(j + minIdx);
                if (ii == 0)
                {
                    break;
                }

                ii--;
            }

            preferMatch = c[rowI + jj] > 1 || (rowI + width + jj + 1 < cells && c[rowI + width + jj + 1] > 0);
            j--;
        }

        positions.Reverse(start, positions.Count - start);
        return true;
    }

    /// <summary>Greedy fallback (fzf FuzzyMatchV1): first occurrence forward, then the shortest window backward.</summary>
    private static bool MatchV1(string text, string pattern, bool caseSensitive, bool fold, out int score, List<int>? positions)
    {
        score = 0;
        var m = pattern.Length;
        int pidx = 0, eidx = -1;
        for (var i = 0; i < text.Length; i++)
        {
            if (CharText.Normalize(text[i], caseSensitive, fold) == pattern[pidx] && ++pidx == m)
            {
                eidx = i + 1;
                break;
            }
        }

        if (eidx < 0)
        {
            return false;
        }

        var sidx = 0;
        pidx = m - 1;
        for (var i = eidx - 1; i >= 0; i--)
        {
            if (CharText.Normalize(text[i], caseSensitive, fold) == pattern[pidx] && --pidx < 0)
            {
                sidx = i;
                break;
            }
        }

        score = CalculateScore(text, pattern, caseSensitive, fold, sidx, eidx, positions);
        return true;
    }

    private static int CalculateScore(string text, string pattern, bool caseSensitive, bool fold, int sidx, int eidx, List<int>? positions)
    {
        int pidx = 0, score = 0, consecutive = 0, firstBonus = 0;
        var inGap = false;
        var prevClass = sidx > 0 ? CharText.ClassOf(text[sidx - 1]) : CharClass.White;
        for (var idx = sidx; idx < eidx; idx++)
        {
            var orig = text[idx];
            var cls = CharText.ClassOf(orig);
            if (pidx < pattern.Length && CharText.Normalize(orig, caseSensitive, fold) == pattern[pidx])
            {
                positions?.Add(idx);
                score += SCORE_MATCH;
                var bonus = BonusMatrix[((int)prevClass * CLASS_COUNT) + (int)cls];
                if (consecutive == 0)
                {
                    firstBonus = bonus;
                }
                else
                {
                    if (bonus >= BONUS_BOUNDARY && bonus > firstBonus)
                    {
                        firstBonus = bonus;
                    }

                    bonus = Math.Max(Math.Max(bonus, firstBonus), BONUS_CONSECUTIVE);
                }

                score += pidx == 0 ? bonus * BONUS_FIRST_CHAR_MULTIPLIER : bonus;
                inGap = false;
                consecutive++;
                pidx++;
            }
            else
            {
                score += inGap ? SCORE_GAP_EXTENSION : SCORE_GAP_START;
                inGap = true;
                consecutive = 0;
                firstBonus = 0;
            }

            prevClass = cls;
        }

        return score;
    }

    private static int BonusFor(CharClass prev, CharClass cls)
    {
        if (cls > CharClass.NonWord)
        {
            switch (prev)
            {
                case CharClass.White:
                    return BONUS_BOUNDARY_WHITE;
                case CharClass.Delimiter:
                    return BONUS_BOUNDARY_DELIMITER;
                case CharClass.NonWord:
                    return BONUS_BOUNDARY;
            }
        }

        if ((prev == CharClass.Lower && cls == CharClass.Upper) || (prev != CharClass.Number && cls == CharClass.Number))
        {
            return BONUS_CAMEL123;
        }

        return cls switch
        {
            CharClass.NonWord or CharClass.Delimiter => BONUS_NON_WORD,
            CharClass.White => BONUS_BOUNDARY_WHITE,
            _ => 0,
        };
    }

    private static int[] BuildBonusMatrix()
    {
        var matrix = new int[CLASS_COUNT * CLASS_COUNT];
        for (var p = 0; p < CLASS_COUNT; p++)
        {
            for (var c = 0; c < CLASS_COUNT; c++)
            {
                matrix[(p * CLASS_COUNT) + c] = BonusFor((CharClass)p, (CharClass)c);
            }
        }

        return matrix;
    }

    /// <summary>Per-thread scratch arrays, reused between calls so that matching does not allocate.</summary>
    private sealed class Buffers
    {
        public int[] H0 = new int[256];
        public int[] C0 = new int[256];
        public int[] B = new int[256];
        public char[] T = new char[256];
        public int[] F = new int[32];
        public int[] H = new int[1024];
        public int[] C = new int[1024];

        public void EnsureRow(int n, int m)
        {
            if (H0.Length < n)
            {
                var size = Math.Max(n, H0.Length * 2);
                H0 = new int[size];
                C0 = new int[size];
                B = new int[size];
                T = new char[size];
            }

            if (F.Length < m)
            {
                F = new int[Math.Max(m, F.Length * 2)];
            }
        }

        public void EnsureMatrix(int cells)
        {
            if (H.Length < cells)
            {
                var size = Math.Max(cells, H.Length * 2);
                H = new int[size];
                C = new int[size];
            }
        }
    }
}
