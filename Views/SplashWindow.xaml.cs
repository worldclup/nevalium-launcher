using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace FlockLauncher.Views;

/// <summary>
/// Startup splash: the word "NEVALIUM" drawn as large letters whose filled pixels are
/// tiny random code characters, with a neon gradient and glow on black.
/// </summary>
public partial class SplashWindow : Window
{
    const string Word = "NEVALIUM";
    const int Scale = 2;          // upscale the block mask for a denser "made of code" look
    const int Gap = 2;            // blank columns between letters
    const string Charset = "01{}[]()<>/\\|=+-*#%&$;:.!?abcdefxyzABXY2357";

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
    const int BaseRows = 6;

    bool[,] _mask = new bool[0, 0];   // word mask [row, col]: true = filled
    int _rows, _cols;                 // word size
    int _bigRows, _bigCols;           // full code-field size (word + margin)
    const int PadR = 2, PadC = 8;     // margin around the word, in cells
    int _revealed;                    // columns revealed so far (left -> right)
    readonly Random _rng = new();

    public event Action? Completed;

    public SplashWindow()
    {
        InitializeComponent();
        BuildMask();
        BuildBack();
        UpdateBar(0);
        // SizeToContent + CenterScreen mis-centers, so center manually once the real size is known.
        SizeChanged += (_, _) => CenterOnScreen();
        Loaded += (_, _) => { CenterOnScreen(); Animate(); };
    }

    void CenterOnScreen()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Top + (area.Height - ActualHeight) / 2;
    }

    void BuildMask()
    {
        // 1) pad each glyph to a fixed width
        var glyphs = new List<bool[][]>();
        foreach (var ch in Word)
        {
            var g = Font[ch];
            int w = 0;
            foreach (var r in g) w = Math.Max(w, r.Length);
            var cells = new bool[BaseRows][];
            for (int r = 0; r < BaseRows; r++)
            {
                cells[r] = new bool[w];
                var row = r < g.Length ? g[r] : "";
                for (int c = 0; c < w; c++) cells[r][c] = c < row.Length && row[c] == '#';
            }
            glyphs.Add(cells);
        }

        int baseCols = 0;
        foreach (var gl in glyphs) baseCols += gl[0].Length;
        baseCols += Gap * (glyphs.Count - 1);

        // 2) compose + upscale
        _rows = BaseRows * Scale;
        _cols = baseCols * Scale;
        _mask = new bool[_rows, _cols];

        int x = 0;
        foreach (var gl in glyphs)
        {
            int w = gl[0].Length;
            for (int r = 0; r < BaseRows; r++)
                for (int c = 0; c < w; c++)
                    if (gl[r][c])
                        for (int dr = 0; dr < Scale; dr++)
                            for (int dc = 0; dc < Scale; dc++)
                                _mask[r * Scale + dr, (x + c) * Scale + dc] = true;
            x += w + Gap;
        }

        _bigRows = _rows + PadR * 2;
        _bigCols = _cols + PadC * 2;
    }

    char RandChar() => Charset[_rng.Next(Charset.Length)];

    // Is this big-field cell part of a NEVALIUM letter?
    bool IsLetter(int bigRow, int bigCol)
    {
        int r = bigRow - PadR, c = bigCol - PadC;
        return r >= 0 && r < _rows && c >= 0 && c < _cols && _mask[r, c];
    }

    // Static code field that fills the ENTIRE background with characters.
    void BuildBack()
    {
        var sb = new StringBuilder();
        for (int r = 0; r < _bigRows; r++)
        {
            for (int c = 0; c < _bigCols; c++) sb.Append(RandChar());
            if (r < _bigRows - 1) sb.Append('\n');
        }
        Back.Text = sb.ToString();
    }

    string BuildArt()
    {
        var art = new StringBuilder();
        for (int r = 0; r < _bigRows; r++)
        {
            for (int c = 0; c < _bigCols; c++)
                art.Append(c < _revealed && IsLetter(r, c) ? RandChar() : ' ');   // bright letters over the field
            if (r < _bigRows - 1) art.Append('\n');
        }
        return art.ToString();
    }

    // Full render (updates the blurred glow too) - used while revealing.
    void Render()
    {
        var s = BuildArt();
        Glow.Text = s;
        Front.Text = s;
    }

    // Cheap shuffle: only the sharp layer changes. Letter positions are fixed, so the
    // blurred glow underneath can stay put - keeps the "code" flicker alive without lag.
    void ShuffleFront() => Front.Text = BuildArt();

    // ASCII progress bar spanning the field width.
    void UpdateBar(double p)
    {
        p = Math.Clamp(p, 0, 1);
        int inner = Math.Max(6, _bigCols - 2);
        int filled = (int)Math.Round(inner * p);
        Bar.Text = "[" + new string('#', filled) + new string('-', inner - filled) + "]";
    }

    void Animate()
    {
        int revealTicks = 16;
        int holdTicks = 47;      // ~5s total at 80ms/tick
        int tick = 0;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        t.Tick += (_, _) =>
        {
            tick++;
            if (tick <= revealTicks)
            {
                // reveal + flicker while the letters materialise
                _revealed = (int)Math.Ceiling(_bigCols * (tick / (double)revealTicks));
                Render();
            }
            else
            {
                // keep the letters shuffling like live code (cheap: sharp layer only)
                _revealed = _bigCols;
                ShuffleFront();
            }

            UpdateBar(tick / (double)(revealTicks + holdTicks));

            if (tick >= revealTicks + holdTicks)
            {
                t.Stop();
                Completed?.Invoke();
            }
        };
        t.Start();
    }
}
