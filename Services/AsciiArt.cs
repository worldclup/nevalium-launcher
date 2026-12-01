using System.Collections.Generic;
using System.Linq;

namespace FlockLauncher.Services;

/// <summary>Shared block-ASCII font: solid banners (for the header) and masks (for the splash).</summary>
public static class AsciiArt
{
    const int Rows = 6;
    public const char Block = '█';

    // '#' = filled; ragged rows are padded to the glyph width when normalised.
    static readonly Dictionary<char, string[]> Font = new()
    {
        ['N'] = new[] { "#    #", "##   #", "# #  #", "#  # #", "#   ##", "#    #" },
        ['E'] = new[] { "######", "#",      "#####",  "#",      "#",      "######" },
        ['V'] = new[] { "#    #", "#    #", "#    #", " #  # ", " #  # ", "  ##  " },
        ['A'] = new[] { "  ##  ", " #  # ", "#    #", "######", "#    #", "#    #" },
        ['L'] = new[] { "#",      "#",      "#",      "#",      "#",      "######" },
        ['I'] = new[] { "#####",  "  #",    "  #",    "  #",    "  #",    "#####"  },
        ['U'] = new[] { "#    #", "#    #", "#    #", "#    #", "#    #", " #### " },
        ['M'] = new[] { "#    #", "##  ##", "# ## #", "#    #", "#    #", "#    #" },
    };

    static List<string[]> Normalise(string word)
    {
        var list = new List<string[]>();
        foreach (var ch in word)
        {
            var g = Font[ch];
            int w = g.Max(r => r.Length);
            var padded = new string[Rows];
            for (int r = 0; r < Rows; r++) padded[r] = (r < g.Length ? g[r] : "").PadRight(w);
            list.Add(padded);
        }
        return list;
    }

    /// <summary>A solid multi-line banner of the word (filled with <paramref name="fill"/>).</summary>
    public static string Solid(string word, char fill, int gap = 1)
    {
        var glyphs = Normalise(word);
        var sep = new string(' ', gap);
        var lines = new string[Rows];
        for (int r = 0; r < Rows; r++)
            lines[r] = string.Join(sep, glyphs.Select(g => g[r])).Replace('#', fill);
        return string.Join("\n", lines);
    }

    /// <summary>A boolean mask of the word, upscaled by <paramref name="scale"/>.</summary>
    public static bool[,] Mask(string word, int scale, int gap, out int rows, out int cols)
    {
        var glyphs = Normalise(word);
        int baseCols = glyphs.Sum(g => g[0].Length) + gap * (glyphs.Count - 1);
        rows = Rows * scale;
        cols = baseCols * scale;
        var mask = new bool[rows, cols];

        int x = 0;
        foreach (var g in glyphs)
        {
            int w = g[0].Length;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < w; c++)
                    if (g[r][c] == '#')
                        for (int dr = 0; dr < scale; dr++)
                            for (int dc = 0; dc < scale; dc++)
                                mask[r * scale + dr, (x + c) * scale + dc] = true;
            x += w + gap;
        }
        return mask;
    }
}
