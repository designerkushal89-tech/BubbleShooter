using System;
using System.Collections.Generic;

namespace Bubble3D
{
    public class HandLevel
    {
        public string name; public int colors, moves, every; public string hint; public string[] rows;
        public HandLevel(string n, int c, int m, int e, string h, string[] r) { name = n; colors = c; moves = m; every = e; hint = h; rows = r; }
    }

    // Level strings: '.' empty, 's' stone, '0'-'5' colour, 'a'-'f' ice-covered colour, 'x' random colour, 'i' random ice.
    public static class Levels
    {
        public const int TOTAL = 3200, WORLDS = TOTAL / 20;

        static readonly HandLevel[] Hand = {
        new HandLevel("First Step",3,24,10,null,new[]{"000111222", "00111222", "000111222", "22200011"}),
        new HandLevel("Stripes",3,24,9,null,new[]{"000000000", "11111111", "222222222", "00000000", "111111111"}),
        new HandLevel("Upside-down Pyramid",4,26,9,null,new[]{"333333333", "22222222", ".1111111.", ".000000.", "..33333..", "..2222..", "...111..."}),
        new HandLevel("Heart",3,28,9,null,new[]{".00...00.", "01100110", "011121110", "01122110", ".0122210.", ".012210.", "..01210..", "...00..."}),
        new HandLevel("Ice Pearls",3,24,10,"Ice bubbles: match next to them to melt the ice.",new[]{"000111222", "0a011b12", "000111222", "1c2a0b10"}),
        new HandLevel("Three Pillars",4,24,9,null,new[]{".d..d..d.", ".0..1..2", ".0..1..2.", ".1..2..0", ".1..2..0.", ".2..0..1"}),
        new HandLevel("Color Fair",4,30,8,null,new[]{"xxxxxxxxx", "xixxxxix", "xxxxxxxxx", "xxixxixx", "xxxxxxxxx", "xixxxxix"}),
        new HandLevel("Arrow",4,28,8,null,new[]{"012323210", "01233210", ".0123210.", ".012210.", "..01210..", "..0110..", "...0b0..."}),
        new HandLevel("Stone Wall",4,30,8,"Stones: match next to them twice, or use Bomb or Fire.",new[]{"xxxxxxxxx", "xxxxxxxx", "xsxsxsxsx", "xxxxxxxx", "xxxxxxxxx"}),
        new HandLevel("Two Hills",5,28,8,null,new[]{"xxxx.xxxx", "xxx..xxx", ".xx...xx.", ".x....x.", ".s.....s."}),
        new HandLevel("Net",5,32,8,null,new[]{"x.x.x.x.x", "xxxxxxxx", "s.i.s.i.s", "xxxxxxxx", "x.x.x.x.x", "xxxxxxxx"}),
        new HandLevel("Asteroid",5,32,8,null,new[]{"xxxsssxxx", "xxsxxsxx", "xsxxixxsx", "xxsxxsxx", "xxxsssxxx"}),
        new HandLevel("Fort",5,36,7,null,new[]{"sxxxxxxxs", "sxxxxxxs", "sxxxxxxxs", "s.xx.xxs", "s..x.x..s", "s..xx..s", "xxxsssxxx"}),
        new HandLevel("Storm",6,34,7,null,new[]{"xxxxxxxxx", "xixxixxi", "xxxxxxxxx", "ixxixxix", "xxxxxxxxx", "xixxixxi", "xxxxxxxxx"}),
        new HandLevel("Lamp",5,32,8,null,new[]{"...xxx...", "...xx...", "..xxxxx..", "sxxxxxxs", "xxxxxxxxx", ".xxxxxx.", "..sssss.."}),
        new HandLevel("Mosaic",6,34,7,null,new[]{"xxxxxxxxx", "xixxxxix", "xxsxsxsxx", "xxixxixx", "xsxxsxxsx", "xxxxxxxx"}),
        new HandLevel("Sparkler",6,36,7,null,new[]{"sxsxsxsxs", "xxxxxxxx", "xixixixix", "xxxxxxxx", "sxsxsxsxs", "xxxxxxxx"}),
        new HandLevel("Final Challenge",6,38,6,null,new[]{"xxxxxxxxx", "xxsxxsxx", "xixxxxxix", "xxxxxxxx", "sxxixxixs", "xxxxxxxx", "xixxsxxix", "xxxxxxxx"}),
        };

        // mulberry32, identical to the web version so level n is the same everywhere
        class Rng
        {
            uint s;
            public Rng(int seed) { s = unchecked((uint)seed); }
            public double Next()
            {
                unchecked
                {
                    s += 0x6D2B79F5u;
                    uint t = (s ^ (s >> 15)) * (1u | s);
                    t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }

        delegate bool Shape(double u, double v, int r, double x);
        static readonly KeyValuePair<string, Shape>[] Shapes = {
            new KeyValuePair<string, Shape>("Full Hive", (u, v, r, x) => true),
            new KeyValuePair<string, Shape>("Upside-down Pyramid", (u, v, r, x) => Math.Abs(u) <= 1.05 - v * 0.85),
            new KeyValuePair<string, Shape>("Diamond", (u, v, r, x) => Math.Abs(u) <= 1.05 - Math.Abs(v - 0.35) * 1.4),
            new KeyValuePair<string, Shape>("Pillars", (u, v, r, x) => r == 0 || Math.Abs(x - 1) <= 0.5 || Math.Abs(x - 4) <= 0.5 || Math.Abs(x - 7) <= 0.5),
            new KeyValuePair<string, Shape>("Two Hills", (u, v, r, x) => Math.Abs(u) > 0.08 + v * 0.55),
            new KeyValuePair<string, Shape>("Ring", (u, v, r, x) => r == 0 || Math.Sqrt((u * 1.1) * (u * 1.1) + ((v - 0.55) * 1.6) * ((v - 0.55) * 1.6)) > 0.5),
            new KeyValuePair<string, Shape>("Net", (u, v, r, x) => r % 2 == 1 || ((int)x) % 2 == 0),
            new KeyValuePair<string, Shape>("Waves", (u, v, r, x) => v <= 0.5 + 0.45 * Math.Sin(u * Math.PI * 1.5)),
            new KeyValuePair<string, Shape>("Stairs", (u, v, r, x) => (u + 1) / 2 >= v * 0.85 - 0.05),
            new KeyValuePair<string, Shape>("Chessboard", (u, v, r, x) => r < 1 || ((int)Math.Floor(x / 2) + (int)Math.Floor(r / 2.0)) % 2 == 0),
            new KeyValuePair<string, Shape>("Arrow", (u, v, r, x) => v < 0.2 || Math.Abs(u) <= 0.2 + v * 0.9),
            new KeyValuePair<string, Shape>("Bell", (u, v, r, x) => Math.Abs(u) <= 0.35 + 0.65 * v * v || v < 0.15),
        };
        // extra shapes, only used after level 200
        static readonly KeyValuePair<string, Shape>[] Shapes2 = {
            new KeyValuePair<string, Shape>("Kite", (u, v, r, x) => Math.Abs(u) <= (v < 0.45 ? 0.3 + v * 1.6 : 1.02 - (v - 0.45) * 1.7)),
            new KeyValuePair<string, Shape>("Windows", (u, v, r, x) => r < 1 || v > 0.8 || Math.Abs(Math.Abs(u) - 0.5) > 0.2),
            new KeyValuePair<string, Shape>("Snake", (u, v, r, x) => r == 0 || Math.Abs(u - 0.5 * Math.Sin(v * 6.3)) < 0.45),
            new KeyValuePair<string, Shape>("Crown", (u, v, r, x) => v < 0.45 || Math.Abs(Math.Sin(u * 4.7)) > 0.25 + v * 0.45),
            new KeyValuePair<string, Shape>("Wings", (u, v, r, x) => r == 0 || Math.Abs(u) >= v * 0.4 && Math.Abs(u) <= 1.1 - v * 0.35),
            new KeyValuePair<string, Shape>("Slanted Lines", (u, v, r, x) => r == 0 || ((int)Math.Floor((x + r * 0.5) / 2)) % 2 == 0),
        };
        static readonly string[] Patterns = { "clusters", "rows", "bands", "mirror", "diagonal" };

        public static HandLevel Get(int n)
        {
            if (n <= Hand.Length) return Hand[n - 1];
            return Gen(n);
        }

        static int ColsOf(int r) { return r % 2 == 1 ? 8 : 9; }
        static double XOf(int r, int c) { return c + (r % 2 == 1 ? 0.5 : 0); }

        static List<int[]> Nb(int r, int c, int rows)
        {
            int[,] o = (r % 2 == 1)
                ? new int[,] { { 0, -1 }, { 0, 1 }, { -1, 0 }, { -1, 1 }, { 1, 0 }, { 1, 1 } }
                : new int[,] { { 0, -1 }, { 0, 1 }, { -1, -1 }, { -1, 0 }, { 1, -1 }, { 1, 0 } };
            var l = new List<int[]>();
            for (int i = 0; i < 6; i++)
            {
                int a = r + o[i, 0], b = c + o[i, 1];
                if (a >= 0 && a < rows && b >= 0 && b < ColsOf(a)) l.Add(new[] { a, b });
            }
            return l;
        }

        static HandLevel Gen(int n)
        {
            var R = new Rng(n * 7919 + 13);
            int tier = (n - 1) / 20, local = (n - 1) % 20;
            int[] tierColors = { 4, 4, 5, 5, 6, 6, 6, 6, 6, 6 };
            int colors = tier < 10 ? tierColors[tier] : new[] { 5, 6, 5, 6, 6 }[tier % 5]; if (local < 3) colors--;
            int rows = Math.Min(8, 5 + local / 7 + (tier >= 5 ? 1 : 0));
            var sh = tier >= 10 && (n * 7 + tier) % 3 == 0 ? Shapes2[(n + tier) / 3 % Shapes2.Length] : Shapes[(n * 5 + tier) % Shapes.Length];
            bool flip = R.Next() < 0.5;
            string pat = Patterns[(int)(R.Next() * Patterns.Length)];

            var on = new bool[rows][];
            for (int r = 0; r < rows; r++)
            {
                on[r] = new bool[ColsOf(r)];
                for (int c = 0; c < ColsOf(r); c++)
                {
                    double x = XOf(r, c); double u = (x - 4) / 4; if (flip) u = -u;
                    on[r][c] = sh.Value(u, (double)r / (rows - 1), r, x);
                }
            }
            var keep = new bool[rows][];
            for (int r = 0; r < rows; r++) keep[r] = new bool[ColsOf(r)];
            var st = new Stack<int[]>();
            for (int c = 0; c < on[0].Length; c++) if (on[0][c]) { keep[0][c] = true; st.Push(new[] { 0, c }); }
            while (st.Count > 0)
            {
                var p = st.Pop();
                foreach (var q in Nb(p[0], p[1], rows)) if (on[q[0]][q[1]] && !keep[q[0]][q[1]]) { keep[q[0]][q[1]] = true; st.Push(q); }
            }
            int count = 0; for (int r = 0; r < rows; r++) for (int c = 0; c < keep[r].Length; c++) if (keep[r][c]) count++;
            if (count < 16)
            {
                count = 0;
                for (int r = 0; r < rows; r++) for (int c = 0; c < keep[r].Length; c++) { keep[r][c] = true; count++; }
            }

            var col = new int[rows][];
            for (int r = 0; r < rows; r++) col[r] = new int[ColsOf(r)];
            int bandH = 1 + (int)(R.Next() * 2);
            int off = (int)(R.Next() * colors);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < ColsOf(r); c++)
                {
                    double x = XOf(r, c);
                    int ci = (int)(R.Next() * colors);
                    if (pat == "clusters" || pat == "mirror")
                    {
                        if (R.Next() < 0.45 && c > 0) ci = col[r][c - 1];
                        else if (R.Next() < 0.35 && r > 0) ci = col[r - 1][Math.Min(c, ColsOf(r - 1) - 1)];
                        if (pat == "mirror" && x > 4) { int mc = ColsOf(r) - 1 - c; ci = col[r][mc]; }
                    }
                    else if (R.Next() > 0.15)
                    {
                        if (pat == "rows") ci = (r / bandH + off) % colors;
                        else if (pat == "bands") ci = Math.Min(colors - 1, (int)Math.Floor(x / 8.01 * colors));
                        else ci = ((int)Math.Floor((x + r * 0.5) / 1.5) + off) % colors;
                    }
                    col[r][c] = ci;
                }

            double iceP = n < 20 ? 0.05 : Math.Min(0.18, 0.04 + tier * 0.015);
            double stoneP = n < 20 ? 0.03 : Math.Min(0.13, 0.03 + tier * 0.012);
            if (tier >= 10) { iceP = 0.05 + 0.035 * (tier % 4); stoneP = 0.03 + 0.025 * (tier / 4 % 4); }
            int stones = 0, ice = 0;
            var outRows = new string[rows];
            for (int r = 0; r < rows; r++)
            {
                var sb = new System.Text.StringBuilder();
                for (int c = 0; c < ColsOf(r); c++)
                {
                    if (!keep[r][c]) { sb.Append('.'); continue; }
                    double q = R.Next();
                    if (q < stoneP && stones < 12) { stones++; sb.Append('s'); }
                    else if (q < stoneP + iceP) { ice++; sb.Append("abcdef"[col[r][c]]); }
                    else sb.Append(col[r][c].ToString());
                }
                outRows[r] = sb.ToString();
            }
            int moves = Math.Max(18, Math.Min(48, (int)Math.Round(count * 0.5 + 6 + stones * 1.2 + ice * 0.3 - local * 0.2, MidpointRounding.AwayFromZero)));
            int every = tier >= 10 ? 7 + tier % 3 - (local > 12 ? 1 : 0) : Math.Max(5, 10 - tier / 2 - (local > 12 ? 1 : 0));
            return new HandLevel(sh.Key, colors, moves, every, null, outRows);
        }
    }
}
