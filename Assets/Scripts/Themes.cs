using UnityEngine;

namespace Bubble3D
{
    public class ThemeData
    {
        public string name; public Color bg, gnd, rail, ceil; public Color[] pal;
        static readonly int[] Balls = { 0xff1a2e, 0xffd000, 0x0a84ff, 0x1fb51c, 0x9d1ff2, 0xff5cc4 }; // red, yellow, blue, green, purple, pink
        public ThemeData(string n, int bg, int gnd, int rail, int ceil)
        {
            name = n; this.bg = Hex(bg); this.gnd = Hex(gnd); this.rail = Hex(rail); this.ceil = Hex(ceil);
            pal = new Color[Balls.Length]; for (int k = 0; k < pal.Length; k++) pal[k] = Hex(Balls[k]);
        }
        public static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1f); }
    }

    public static class Themes
    {
        public static readonly ThemeData[] All = {
            new ThemeData("Enchanted Forest", 0x2f8fe8, 0x2f7d3a, 0x9bf07a, 0x4a35c8), new ThemeData("Frozen Peaks", 0x6fb4e8, 0x9fc6dc, 0xe8f8ff, 0x3f7fd0), new ThemeData("Volcanic Caves", 0x8a3a30, 0x5a2a18, 0xffa040, 0xa03a28),
            new ThemeData("Mystic Reef", 0x18a0b8, 0x127a5a, 0x7affea, 0x1a6fb0), new ThemeData("Sky Kingdom", 0xb48fe0, 0x9a6fa8, 0xffe0f6, 0x7a4fd0) };
        public static int IndexFor(int level) { return (level - 1) / 20 % All.Length; }
        public static ThemeData For(int level) { return All[IndexFor(level)]; }
        // the five worlds repeat; later rounds get a number: "Frozen Peaks 2"
        public static string WorldName(int world) { int round = world / All.Length; return All[world % All.Length].name + (round > 0 ? " " + (round + 1) : ""); }
    }
}
