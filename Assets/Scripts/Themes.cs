using UnityEngine;

namespace Bubble3D
{
    public class ThemeData
    {
        public string name, intro, skin;
        public Color bg, gnd, rail, ceil;
        public Color[] pal;
        public ThemeData(string n, string i, int bg, int gnd, int rail, int ceil, int[] pal, string skin)
        {
            name = n; intro = i; this.skin = skin;
            this.bg = Hex(bg); this.gnd = Hex(gnd); this.rail = Hex(rail); this.ceil = Hex(ceil);
            this.pal = new Color[pal.Length];
            for (int k = 0; k < pal.Length; k++) this.pal[k] = Hex(pal[k]);
        }
        public static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1f); }
    }

    public static class Themes
    {
        public static readonly ThemeData[] All = {
        new ThemeData("Samundar","Chamakdaar candy bubbles",0x062a2a,0x0b3b39,0x1f8a7d,0xff6f59,new[]{0xf01824,0xffc010,0x1fd02a,0x1f66f5,0xff52e0,0x8a1fe0},"candy"),
        new ThemeData("Jungle","Jaadui jungle, raat mein chamakta hua",0x0b220f,0x1d3a12,0x4f8a2b,0x9bd14b,new[]{0xf0283a,0xffc414,0x35cf2e,0x18c4d8,0xff57e4,0x9326e6},"candy"),
        new ThemeData("Antariksh","Bubble ab chhalle wale chhote grah hain",0x060918,0x0b0f2a,0x6c7bff,0x8ea0ff,new[]{0xff5e78,0xffd166,0x06d6a0,0x48b5ff,0xff9f43,0xb48cff},"planet"),
        new ThemeData("Diwali","Bubble ab jalte diyon jaise chamakte hain",0x2a0a14,0x3a0f1c,0xffb020,0xff7a1a,new[]{0xff3b3b,0xffd60a,0x2dd881,0x3fa9f5,0xff8a00,0xff5ccf},"lamp"),
        new ThemeData("Registan","Bubble ab tarashe hue registani pathar jaise hain",0x3a2412,0x5a3a1c,0xd9a05b,0x2bb3a3,new[]{0xd94f30,0xf2c14e,0x7fb069,0x2bb3a3,0x3d5a98,0xc9748f},"dodeca"),
        new ThemeData("Barfeela pahad","Bubble ab barf ke kristal ban gaye",0x0d2238,0x26496b,0xbfe6ff,0x7fd1ff,new[]{0xff6b8b,0xffe066,0x6ee7b7,0x60a5fa,0xffa94d,0xc4a1ff},"gem"),
        new ThemeData("Candy land","Bubble ab meethe donut hain",0x3b1030,0x4a1640,0xff9ecf,0x7ef0c8,new[]{0xff4f81,0xffe45e,0x5be7a9,0x56cbf9,0xff9f1c,0xb388eb},"donut"),
        new ThemeData("Jwalamukhi","Bubble ab tapte laava ke gole hain",0x1a0a06,0x2a0f08,0xff5a1f,0xffb000,new[]{0xff2e2e,0xffd400,0x39e75f,0x00c8ff,0xff8c00,0xe36bff},"lava"),
        new ThemeData("Neon shehar","Bubble ab neon ke chamakte dibbe hain",0x07060f,0x0a0a1a,0x00f0ff,0xff2bd6,new[]{0xff2bd6,0xfff200,0x39ff14,0x00e5ff,0xff7a00,0x9b5cff},"cube"),
        new ThemeData("Baadal mahal","Bubble ab chamakte moti hain",0x1b2a4a,0x3b5488,0xf5d27a,0xffffff,new[]{0xff6f91,0xffd966,0x7ee8c1,0x8fc7ff,0xffb38a,0xd2a8ff},"pearl"),
        };
        public static int IndexFor(int level) { return Mathf.Min(All.Length - 1, (level - 1) / 20); }
        public static ThemeData For(int level) { return All[IndexFor(level)]; }
        public static int FirstLevel(int themeIndex) { return themeIndex * 20 + 1; }
    }
}
