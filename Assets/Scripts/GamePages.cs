using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // All full-screen pages. Each one is a design picture (Resources/UI/s_*.png) with live numbers, bars and buttons on top.
    // Positions are pixels of the design picture.
    public partial class GameController
    {
        string page = "home", popup; readonly List<string> nav = new List<string>(); int sel = 1, world, mapPage, tab;
        static readonly string[] Pages = { "home", "worlds", "levels", "boost", "daily", "store", "mission", "settings", "profile", "board", "chest", "ach", "spin", "how", "skins" };

        // ---------- moving between pages ----------
        void Home() { nav.Clear(); Open("home"); sel = Mathf.Clamp(prog.unlocked, 1, Levels.TOTAL); if (GiftReady() && !giftShown) { giftShown = true; Go("daily"); } }
        bool giftShown;
        void Go(string p, int t = 0)
        {
            if (p == "home") { Home(); return; } if (state == St.Menu && page != p) nav.Add(page); else if (state != St.Menu) nav.Clear();
            if (p == "levels") world = (Mathf.Clamp(prog.unlocked, 1, Levels.TOTAL) - 1) / 20; if (p == "worlds") mapPage = (Mathf.Clamp(prog.unlocked, 1, Levels.TOTAL) - 1) / 100; tab = t; Open(p);
        }
        void GoWorld(int w) { Go("levels"); world = w; }
        void Open(string p) { homeGo = null; homeDown = -1; hoBits.Clear(); CheckDay(); starCount = null; state = St.Menu; cardUp = false; popup = null; page = p; fade = 1; toastT = 0; UpdateGuide(); if (p == "board" && prog.lastRank > 0) popup = "league"; }
        void Back() { if (popup != null) { popup = null; return; } string p = nav.Count > 0 ? nav[nav.Count - 1] : "home"; if (nav.Count > 0) nav.RemoveAt(nav.Count - 1); Open(p); }
        void StartPlay(int lv) { if (Lives() <= 0) { popup = "life"; return; } popup = null; PlayLevel(lv); }

        void DrawPage()
        {
            bool was = GUI.enabled; if (popup != null) GUI.enabled = false;
            switch (page)
            {
                case "home": PHome(); break; case "worlds": PWorlds(); break; case "levels": PLevels(); break; case "boost": PBoost(); break; case "daily": PDaily(); break; case "store": PStore(); break; case "mission": PMission(); break;
                case "settings": PSettings(); break; case "profile": PProfile(); break; case "board": PBoard(); break; case "chest": PChest(); break; case "ach": PAch(); break; case "spin": PSpin(); break; case "skins": PSkins(); break; default: PHow(); break;
            }
            GUI.enabled = was;
        }
        void Dot(float x, float y, float size = 44) { float s = size + 4 * Mathf.Sin(clock * 6); Icon(x, y, s, "badge"); TC(x, y, 40, size * .68f, "!", White, None); }
        void TopBar()
        {
            Wallet(46); if (Hot(new Rect(14, 8, 250, 78))) popup = "life"; if (Hot(new Rect(284, 8, 268, 78))) Go("store", 1); if (Hot(new Rect(568, 8, 252, 78))) Go("store", 2); if (page != "settings" && Hot(new Rect(840, 4, 86, 86))) Go("settings");
        }
        void BackBtn(float y = 1510) { if (Hot(new Rect(24, y, 142, 142))) Back(); }
        void Track2(Rect r, float part, string s, float size = 28, string fill = "barfill") // progress bar with its own dark track
        { Nine(r, "white", r.height / 2, 31, ThemeData.Hex(0x261a5c)); Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), part, fill); TC(r.center.x, r.center.y, r.width - 20, size, s, White, fill == "barfill" ? LineG : LineB); }
        void Fill(Rect r, float part, string fill = "barfill") { part = Mathf.Clamp01(part); if (part > 0) Pill(new Rect(r.x, r.y, Mathf.Max(r.height * .9f, r.width * part), r.height), fill); }

        bool EventReady() { return MissionReady() || GoalReady() || prog.lastRank > 0 || ChestLeft(0) == 0; } // something to collect on the Events page
        // The home picture has its own pixels: 864 x 1821 for the design, plus soft edges (130 left and right, 80 above, 143 below) for other screen shapes. Movement: GameHome.cs
        void PHome()
        {
            if (Paint) homeDown = -1; HomeSheet(); int l = Lives(); TC(76, 86, 56, 36, l.ToString(), White, ThemeData.Hex(0x9c0f14)); TC(167, 88, 88, 31, l >= MAXL ? "Full" : LifeClock(), White, Line); TC(418, 88, 92, 32, N(prog.coins), White, Line); TC(645, 88, 72, 32, N(prog.gems), White, Line);
            if (Hot(new Rect(30, 46, 238, 82))) popup = "life"; if (Hot(new Rect(290, 46, 232, 82))) { Go("store", 1); return; } if (Hot(new Rect(538, 46, 206, 82))) { Go("store", 2); return; }
            HomeBtn(0, () => { sel = Mathf.Clamp(prog.unlocked, 1, Levels.TOTAL); Go("boost"); }); HomeBtn(1, () => Go("worlds")); HomeBtn(2, () => Go("daily")); HomeBtn(3, () => Go("store")); HomeBtn(4, () => Go("spin")); HomeBtn(5, OpenSkins); HomeBtn(6, () => Go("settings"));
            if (GiftReady()) Dot(198, 1501, 52); if (SpinFree()) Dot(608, 1501, 52); if (EventReady()) Dot(836, 54, 46);
        }

        void PWorlds()
        {
            Sheet("s_worlds"); TopBar(); int last = (Levels.WORLDS - 1) / 5; mapPage = Mathf.Clamp(mapPage, 0, last);
            float[] nx = { 226, 744, 211, 675, 357 }, ny = { 532, 671, 905, 1020, 1290 }, sy = { 591, 728, 964, 1082, 1353 }, sx = { 258, 774, 247, 712, 380 }, lx = { 228, 744, 205, 665, 351 }, ly = { 420, 560, 790, 942, 1208 };
            Rect[] land = { new Rect(30, 320, 430, 360), new Rect(500, 440, 380, 380), new Rect(70, 710, 390, 350), new Rect(470, 830, 400, 400), new Rect(60, 1060, 550, 380) }; int go = -1;
            for (int i = 0; i < 5; i++)
            {
                int w = mapPage * 5 + i; bool open = prog.unlocked > w * 20; { string wn = Themes.WorldName(w); int sp = wn.IndexOf(' '); Two(nx[i], ny[i], 184, 32, (w + 1) + ". " + wn.Substring(0, sp), wn.Substring(sp + 1), ThemeData.Hex(0x2b0b38)); }
                TC(sx[i], sy[i], 92, 29, WorldStars(w) + "/60", White, Line); if (!open) Icon(lx[i], ly[i], 84, "i_lock2"); if (WorldReady(w)) Dot(nx[i] + 100, ny[i] - 40);
                if (GUI.Button(land[i], GUIContent.none, GUIStyle.none)) { sfx.Play("click"); if (open) go = w; else Toast("Finish level " + w * 20 + " to open this world"); }
            }
            if (Hot(new Rect(6, 768, 60, 96), mapPage > 0, 24)) mapPage--; if (Hot(new Rect(876, 768, 60, 96), mapPage < last, 24)) mapPage++;
            if (Hot(new Rect(803, 290, 122, 124), true, 28)) { go = (Mathf.Min(prog.unlocked, Levels.TOTAL) - 1) / 20; for (int w = 0; w * 20 < prog.unlocked && w < Levels.WORLDS; w++) if (WorldReady(w)) { go = w; break; } }
            if (Hot(new Rect(815, 437, 116, 126), true, 28)) Go("chest"); if (ChestLeft(0) == 0) Dot(912, 448);
            if (starCount == null) CountStars(); Fill(new Rect(246, 1518, 364, 38), starCount[2] / (3f * Levels.TOTAL), "loadfill"); TC(428, 1538, 340, 34, N(starCount[2]) + " / " + N(3 * Levels.TOTAL), White, LineB);
            Icon(72, 1590, 112, "back"); if (Hot(new Rect(16, 1534, 112, 112))) Back(); else if (go >= 0) GoWorld(go);
        }

        void PLevels()
        {
            Sheet("s_levels"); world = Mathf.Clamp(world, 0, Levels.WORLDS - 1); int stars = WorldStars(world); if (Hot(new Rect(30, 22, 100, 100))) { Back(); return; }
            Img(new Rect(95, 150, 752, 204), Pic("banner" + world % 5)); TC(470, 214, 460, 48, Themes.WorldName(world), White, Line); Icon(400, 290, 58, "i_star"); TL(438, 290, 200, 42, stars + "/60", White, Line);
            if (Hot(new Rect(12, 200, 70, 100), world > 0, 24)) { world--; fade = .4f; } if (Hot(new Rect(860, 200, 70, 100), world < Levels.WORLDS - 1, 24)) { world++; fade = .4f; }
            for (int i = 0; i < 5; i++) Icon(368 + 51 * i, 384, 27, "white", i == world % 5 ? ThemeData.Hex(0xffc21a) : ThemeData.Hex(0x5c6a95));
            for (int i = 0; i < 20; i++)
            {
                int lv = world * 20 + i + 1, s = prog.stars[lv]; float x = 131 + 169.6f * (i % 5), y = 505 + 192 * (i / 5); bool open = lv <= prog.unlocked, now = lv == prog.unlocked && s == 0; var r = new Rect(x - 78, y - 76, 156, 152);
                bool hit = open && GUI.Button(r, GUIContent.none, GUIStyle.none); if (open && Paint && Pressed(r)) y += 4; float g = now ? 6 + 4 * Mathf.Sin(clock * 5) : 0;
                Img(new Rect(x - 78 - g, y - 76 - g, 156 + 2 * g, 152 + 2 * g), Pic(now ? "tile_now" : open ? "tile_done" : "tile_lock")); TC(x, y - 24, 130, lv > 999 ? 50 : 60, lv.ToString(), White, open && !now ? ThemeData.Hex(0x7a3306) : Line);
                if (now) TC(x, y + 32, 120, 36, "PLAY", White, LineP); else if (!open) Icon(x, y + 32, 58, "i_lock"); else for (int k = 0; k < 3; k++) Icon(x + (k - 1) * 40, y + 34, 45, k < s ? "i_star" : "star_empty", k < s ? White : new Color(.5f, .35f, .25f, .75f));
                if (hit) { sfx.Play("click"); sel = lv; Go("boost"); return; }
            }
            Fill(new Rect(240, 1378, 262, 42), stars / 60f, "loadfill"); Icon(237, 1397, 62, "i_star"); TC(372, 1399, 220, 34, stars + "/60", White, LineB); bool claim = WorldReady(world);
            if (claim) { Pill(new Rect(212, 1364, 290, 68), "b_green"); TC(357, 1397, 220, 38, "Claim", White, LineG); Dot(560, 1296); } else if (prog.worldDone.Contains(world)) Icon(556, 1300, 62, "i_check");
            if (Hot(new Rect(34, 1282, 548, 174), true, 40)) { if (claim) TakeWorld(world); else Toast(prog.worldDone.Contains(world) ? "Already collected" : "Get all 60 stars: 500 coins, 20 gems"); }
        }

        void PBoost()
        {
            Sheet("s_boost"); TopBar(); TC(470, 476, 460, 40, "Level " + sel, White, Line); float[] xs = { 174, 472, 769 }, plus = { 252, 548, 846 };
            for (int i = 0; i < 6; i++)
            {
                float x = xs[i % 3], y = i < 3 ? 860 : 1264; if (i == 5) { TC(x, y, 180, 40, "Free", LineG, None); break; }
                TC(x + 6, y, 74, 46, prog.inv[i].ToString(), Ink, None); Icon(x - 104, y, 40, "i_coins"); TL(x - 80, y, 62, 28, PRICE[i].ToString(), Ink, None);
                if (Hot(new Rect(plus[i % 3] - 36, y - 36, 72, 72)) && Pay(PRICE[i])) { Give(0, i); Toast("+1 " + BN[i]); }
            }
            BackBtn(1502); SkinBtn(840, 1498); if (Hot(new Rect(208, 1443, 524, 134))) StartPlay(sel);
        }

        void PDaily()
        {
            Sheet("s_daily"); int now = GiftIndex(); bool rdy = GiftReady(); Rect[] c = { new Rect(62, 735, 202, 246), new Rect(278, 735, 186, 241), new Rect(479, 735, 188, 241), new Rect(682, 735, 194, 241), new Rect(65, 1006, 197, 272), new Rect(278, 1006, 208, 272) };
            for (int i = 0; i < 7; i++)
            {
                bool got = i < now || i == now && !rdy, cur = i == now && rdy; if (i == 6) { if (got) Icon(850, 1024, 66, "i_check"); break; } var r = c[i]; float x = r.center.x;
                Nine(r, cur ? "card_on" : "card", 30, 30, White); TC(x, r.y + 34, r.width - 20, 36, "Day " + (i + 1), Ink, None); Icon(x, r.y + r.height * .5f, i == 5 ? 150 : 116, GiftPic[i]); TC(x, r.yMax - 38, r.width - 20, 42, GiftText(i), Ink, None); if (got) Icon(r.xMax - 12, r.y + 8, 52, "i_check");
            }
            if (Hot(new Rect(810, 396, 98, 98))) { Back(); return; } var b = new Rect(148, 1321, 642, 136);
            if (rdy) { if (Hot(b)) { int i = GiftIndex(); TakeGift(); Toast(i == 6 ? "+300 coins, +15 gems, +1 of each booster" : "Day " + (i + 1) + ": " + (GiftCoins[i] > 0 ? "+" + GiftCoins[i] + " coins" : GiftGems[i] > 0 ? "+" + GiftGems[i] + " gems" : "+1 " + BN[GiftItem[i]])); } }
            else { Pill(new Rect(b.x - 6, b.y - 5, b.width + 12, b.height + 10), "b_gray"); TC(470, 1388, 560, 50, "Come back tomorrow", White, Line); }
        }

        // ---------- store: everything costs coins or gems that are earned by playing ----------
        static readonly int[] PackPrice = { 430, 1200, 2800 }, PackCount = { 2, 5, 10 }; static readonly int[][] PackItems = { new[] { 0, 1, 2, 3 }, new[] { 0, 1, 3, 4 }, new[] { 0, 1, 2, 3, 4 } };
        static readonly int[] SwapGems = { 5, 15, 40 }, SwapCoins = { 60, 200, 600 }, GemCoins = { 100, 280, 700 };
        void BuyPack(int i) { if (!Pay(PackPrice[i])) return; foreach (int k in PackItems[i]) prog.inv[k] += PackCount[i]; prog.Save(); sfx.Play("power"); Toast("+" + PackCount[i] + " of each"); }
        void Price(float x, float y, float size, string icon, int v) { string s = N(v); float w = s.Length * size * .56f; Icon(x - w / 2 - size * .3f, y, size * 1.25f, icon); TL(x - w / 2 + size * .45f, y, w + size, size, s, White, LineG); }
        void PStore()
        {
            Sheet(tab == 0 ? "s_store" : "s_store2"); TopBar(); if (page != "store") return; Icon(72, 1590, 112, "back"); if (Hot(new Rect(16, 1534, 112, 112))) { Back(); return; } string[] tn = { "Bundles", "Coins", "Gems", "Power-ups" }, ti = { "i_star", "i_coins", "i_gem", "i_bolt" }; float[] tx = { 20, 262, 477, 695 }, tw = { 234, 206, 208, 226 };
            for (int i = 0; i < 4; i++) { var r = new Rect(tx[i], 366, tw[i], 92); Pill(r, i == tab ? "t_on" : "t_off"); Icon(r.x + 48, r.center.y, 50, ti[i]); Txt(new Rect(r.x + 76, r.y, r.width - 92, 88), tn[i], 33, i == tab ? ThemeData.Hex(0x4a1a10) : White, i == tab ? None : Line); if (Hot(r)) tab = i; }
            if (tab == 0)
            {
                float[][] px = { new[] { 458f, 584, 705, 818 }, new[] { 94f, 197, 300, 402 }, new[] { 540f, 624, 708, 792, 872 } }; float[] iy = { 624, 1098, 1098 }, px0 = { 647, 240, 704 }, py = { 743, 1196, 1196 }; Rect[] hb = { new Rect(498, 706, 300, 76), new Rect(91, 1163, 298, 68), new Rect(554, 1163, 300, 68) };
                for (int i = 0; i < 3; i++) { for (int k = 0; k < px[i].Length; k++) { Icon(px[i][k], iy[i], i == 0 ? 74 : 60, BI[PackItems[i][k]]); TC(px[i][k], iy[i] + (i == 0 ? 54 : 43), 100, i == 0 ? 32 : 28, "x" + PackCount[i], White, Line); } Price(px0[i], py[i], 40, "i_coins", PackPrice[i]); if (Hot(hb[i])) BuyPack(i); }
                Icon(158, 1452, 150, "i_heart"); TL(262, 1412, 340, 52, "Full Lives", White, LineP); TL(262, 1466, 340, 32, Lives() >= MAXL ? "You have all 5 hearts" : "Refill all 5 hearts", White, LineP); Price(750, 1446, 46, "i_coins", LIFE_COST); if (Hot(new Rect(612, 1402, 278, 92))) { if (Lives() >= MAXL) Toast("Hearts are full"); else if (FillLives()) Toast("Hearts are full!"); }
                return;
            }
            int n = tab == 3 ? 5 : 3; float h = tab == 3 ? 178 : 210;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(30, 492 + i * (h + 14), 880, h); float cy = r.center.y; Nine(r, "row", 46, 46, White); var b = new Rect(654, cy - 45, 220, 90); bool hit = GUI.Button(b, GUIContent.none, GUIStyle.none); if (Paint && Pressed(b)) b.y += 4; Pill(b, "b_green");
                if (tab == 3) { Icon(130, cy, 126, BI[i]); TL(226, cy - 26, 400, 50, BN[i], Ink, None); TL(226, cy + 28, 400, 32, "You have " + prog.inv[i], Violet, None); Price(764, b.center.y, 44, "i_coins", PRICE[i]); if (hit && Pay(PRICE[i])) { Give(0, i); Toast("+1 " + BN[i]); } }
                else if (tab == 1) { Icon(130, cy, 100 + 24 * i, "i_coins"); TL(240, cy, 380, 60, N(SwapCoins[i]) + " coins", Ink, None); Price(764, b.center.y, 44, "i_gem", SwapGems[i]); if (hit) { if (prog.gems < SwapGems[i]) Toast("Not enough gems"); else { prog.gems -= SwapGems[i]; Give(SwapCoins[i], -1); Toast("+" + SwapCoins[i] + " coins"); } } }
                else { Icon(130, cy, 90 + 22 * i, "i_gem"); TL(240, cy, 380, 60, SwapGems[i] + " gems", Ink, None); Price(764, b.center.y, 44, "i_coins", GemCoins[i]); if (hit && Pay(GemCoins[i])) { Give(0, -1, SwapGems[i]); Toast("+" + SwapGems[i] + " gems"); } }
            }
            if (tab != 3) Txt(new Rect(80, 1180, 780, 200), tab == 1 ? "Earn more coins: win levels, finish missions and open chests." : "Earn more gems: pop bubbles with gems, take the daily reward and spin the wheel.", 40, White, Line, TextAnchor.MiddleCenter, true);
        }

        void PMission()
        {
            Sheet("s_mission"); TopBar(); if (page != "mission") return; var m = Missions(); int done = MissionsDone(); Fill(new Rect(66, 684, 550, 38), done / 4f); TC(341, 703, 300, 34, done + " / 4", White, LineG);
            if (Hot(new Rect(258, 450, 224, 92))) Go("ach"); if (Hot(new Rect(492, 450, 214, 92))) Go("board"); if (Hot(new Rect(717, 450, 212, 92))) Go("chest"); if (GoalReady()) Dot(466, 460); if (prog.lastRank > 0) Dot(690, 460); if (ChestLeft(0) == 0) Dot(912, 460);
            if (page != "mission") return; if (BigReady()) { if (Btn(new Rect(670, 676, 214, 66), "Claim", "b_green", true, 38)) TakeBig(); Dot(872, 680); } else if (prog.bigDone) Icon(860, 716, 66, "i_check");
            float[] yc = { 809, 923, 1037, 1152 };
            for (int i = 0; i < 4; i++)
            {
                float y = yc[i]; bool ok = prog.mProg[i] >= m[i].need; Icon(110, y, 94, m[i].icon); TL(187, y - 24, 380, 38, m[i].text, Ink, None); Track2(new Rect(187, y + 7, 366, 38), prog.mProg[i] / (float)m[i].need, prog.mProg[i] + " / " + m[i].need, 30);
                Nine(new Rect(577, y - 45, 128, 92), "white", 20, 31, ThemeData.Hex(0xe3d2fa)); Icon(641, y - 16, 62, m[i].coins > 0 ? "i_coins" : "i_gem"); TC(641, y + 27, 110, 32, "x" + (m[i].coins > 0 ? m[i].coins : m[i].gems), Ink, None);
                if (prog.mDone[i]) Icon(806, y, 78, "i_check"); else if (ok) { if (Btn(new Rect(720, y - 35, 178, 70), "Claim", "b_green", true, 38)) TakeMission(i); Dot(886, y - 28); } else if (Btn(new Rect(720, y - 35, 178, 70), "Go", "b_blue", true, 40)) { Go("levels"); return; }
            }
            int now = GiftIndex(); bool rdy = GiftReady(); float[] cxs = { 97, 220, 345, 472, 595, 718, 843 };
            for (int i = 0; i < 7; i++)
            {
                bool got = i < now || i == now && !rdy; if (i == now && rdy) Nine(new Rect(cxs[i] - 62, 1332, 124, 162), "card_on", 24, 30, White);
                if (got) Icon(cxs[i], 1396, 78, "i_check"); else { Icon(cxs[i], 1380, 78, GiftPic[i]); TC(cxs[i], 1430, 108, 29, i == 6 ? "Mega" : GiftText(i), Ink, None); } TC(cxs[i], 1467, 108, 27, "Day " + (i + 1), Ink, None);
            }
            if (Hot(new Rect(24, 1326, 890, 176), true, 34)) Go("daily"); BackBtn();
        }

        void Toggle(float y, string key, bool on, Action<bool> set) { var r = new Rect(701, y - 34, 157, 68); Img(r, Pic(on ? "tog_on" : "tog_off")); TC(on ? 752 : 806, y, 90, 34, on ? "ON" : "OFF", White, None); if (Hot(r)) set(!on); }
        void PSettings()
        {
            Sheet("s_settings"); TopBar(); if (page != "settings") return; var oldSave = OldSave();
            Toggle(580, "", !sfx.muted, v => { sfx.muted = !v; PlayerPrefs.SetInt("bubble3d-mute", v ? 0 : 1); PlayerPrefs.Save(); }); Toggle(708, "", sfx.MusicOn, v => sfx.MusicOn = v);
            TL(235, 812, 440, 41, "Vibration", ThemeData.Hex(0x2a0d3a), None); TL(235, 852, 440, 29, "Phone buzz on big moments", ThemeData.Hex(0x4a2a55), None); Toggle(833, "", PlayerPrefs.GetInt("bubble3d-buzz", 1) == 1, v => { PlayerPrefs.SetInt("bubble3d-buzz", v ? 1 : 0); PlayerPrefs.Save(); if (v) Buzz(); });
            TC(715, 977, 150, 35, QNames[quality], Ink, None); if (Hot(new Rect(616, 942, 242, 70))) { SetQuality((quality + 1) % 3); PlayerPrefs.Save(); }
            string[] t = { "How to Play", "My Profile", oldSave != null ? "Undo Reset" : "Reset Progress", "Achievements" };
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(i % 2 == 0 ? 74 : 484, i < 2 ? 1092 : 1212, i % 2 == 0 ? 392 : 384, 102); Txt(new Rect(r.x + 126, r.y, r.width - 140, 96), t[i], 37, ThemeData.Hex(0x2a0d3a), None, TextAnchor.MiddleLeft); if (!Hot(r)) continue;
                if (i == 0) Go("how"); else if (i == 1) Go("profile"); else if (i == 3) Go("ach"); else popup = oldSave != null ? "undo" : "reset"; return;
            }
            Icon(143, 1382, 84, "i_event"); TL(204, 1364, 560, 39, "Events", ThemeData.Hex(0x2a0d3a), None); TL(204, 1402, 600, 28, "Missions, achievements, league and chests", ThemeData.Hex(0x4a2a55), None); if (EventReady()) Dot(842, 1342, 48); if (Hot(new Rect(76, 1332, 789, 102))) { Go("mission"); return; }
            TC(466, 1462, 600, 30, "Version " + Application.version, ThemeData.Hex(0x4a2a55), None); BackBtn(1504);
        }
        // Reset asks first and keeps the old progress, so it can be brought back until the new one has come further.
        Progress oldCache; bool oldRead;
        Progress OldSave() { if (!oldRead) { oldRead = true; oldCache = Progress.LoadOld(); } return oldCache != null && oldCache.unlocked >= prog.unlocked ? oldCache : null; }
        void ResetProgress() { prog.SaveOld(); oldRead = false; prog = new Progress { name = prog.name }; CheckDay(); prog.Save(); Toast("Progress was reset"); }
        void UndoReset() { var o = OldSave(); if (o == null) return; prog = o; Progress.DropOld(); oldRead = true; oldCache = null; CheckDay(); prog.Save(); Toast("Progress is back!"); }

        // ---------- profile ----------
        TouchScreenKeyboard keys;
        void PollName()
        {
            if (keys == null || keys.status == TouchScreenKeyboard.Status.Visible) return;
            if (keys.status == TouchScreenKeyboard.Status.Done) { string n = (keys.text ?? "").Trim(); if (n.Length > 0) { prog.name = n.Length > 14 ? n.Substring(0, 14) : n; prog.Save(); } } keys = null;
        }
        static readonly string[] BadgeText = { "Complete 50 levels", "Pop 10,000 bubbles", "Have 2,000 coins", "Open 5 Mystic Chests", "Use power-ups 100 times" };
        void PProfile()
        {
            Sheet("s_profile"); TopBar(); if (page != "profile") return; if (starCount == null) CountStars(); int lv = Mathf.Clamp(prog.unlocked, 1, Levels.TOTAL), w = (lv - 1) / 20;
            TL(296, 502, 300, 48, prog.name, Ink, None); if (Hot(new Rect(602, 470, 74, 60), true, 18)) { if (TouchScreenKeyboard.isSupported) keys = TouchScreenKeyboard.Open(prog.name, TouchScreenKeyboardType.Default, false, false, false, false, "Your name", 14); else Toast("Change your name on the phone"); }
            TL(300, 566, 360, 33, "Best combo: x" + prog.bestCombo, Violet, None);
            int xp = prog.wins * 50 + starCount[1] * 25 + prog.popped, L = 1; while (xp >= 500 * L) { xp -= 500 * L; L++; } TC(797, 560, 110, 62, L.ToString(), White, LineP); Fill(new Rect(372, 638, 502, 44), xp / (500f * L)); TC(600, 660, 400, 34, N(xp) + " / " + N(500 * L), White, LineG); Icon(332, 655, 92, "i_star"); TC(332, 660, 70, 32, "XP", LineP, None);
            string time = (int)(prog.playSec / 3600) + "h " + (int)(prog.playSec / 60 % 60) + "m"; string[] v = { N(prog.trophies), N(starCount[0]), (prog.plays > 0 ? Mathf.Min(100, 100 * prog.wins / prog.plays) : 0) + "%", time }; for (int i = 0; i < 4; i++) TC(145 + 218.5f * i, 866, 180, 44, v[i], Ink, None);
            Img(new Rect(68, 1062, 150, 78), Pic("banner" + w % 5)); TL(233, 1112, 304, 37, Themes.WorldName(w), Violet, None); TL(597, 1108, 190, 42, lv + "/" + N(Levels.TOTAL), Violet, None); if (Hot(new Rect(794, 1046, 78, 78))) { Go("levels"); return; }
            if (Hot(new Rect(713, 1207, 182, 56))) { Go("ach"); return; } bool[] ok = { starCount[0] >= 50, prog.popped >= 10000, prog.coins >= 2000, prog.chests >= 5, prog.boosts >= 100 }; float[] bx = { 50, 222, 392, 564, 736 };
            for (int i = 0; i < 5; i++) { var r = new Rect(bx[i], 1274, 166, 204); if (!ok[i]) { Nine(r, "white", 24, 31, new Color(.75f, .74f, .9f, .62f)); Icon(r.center.x + 52, r.y + 26, 50, "i_lock"); } if (Hot(r, true, 24)) Toast(BadgeText[i]); }
            BackBtn();
        }

        void PBoard()
        {
            Sheet("s_board"); TopBar(); if (page != "board") return; int me = Board(); var left = Monday(DateTime.Now).AddDays(7) - DateTime.Now;
            Nine(new Rect(20, 440, 900, 78), "white", 39, 31, ThemeData.Hex(0x1b2f9e)); TC(470, 478, 860, 34, "Ends in " + (int)left.TotalDays + "d " + left.Hours + "h   •   All rivals are computer players", White, Line);
            Func<KeyValuePair<string, int>, string> nm = b => b.Key == "" ? prog.name : b.Key; TC(788, 591, 190, 36, nm(board[0]), White, Line); TL(764, 640, 110, 36, N(board[0].Value), White, Line); float[] ys = { 826, 932, 1036, 1138, 1240 };
            for (int i = 0; i < 5; i++) { TL(286, ys[i], 390, 44, nm(board[i]) + (i == me ? " (you)" : ""), i == me ? Violet : Ink, None); TC(826, ys[i], 120, 40, N(board[i].Value), Ink, None); }
            TC(90, 1415, 74, 48, (me + 1).ToString(), White, Line); TL(276, 1394, 250, 40, prog.name, Ink, None); TL(276, 1440, 250, 29, "Win levels to climb", Violet, None); TC(674, 1418, 116, 38, N(prog.points), White, Line); Icon(800, 1416, 40, "i_coins"); TC(846, 1416, 72, 32, "+" + RankCoins(me + 1), White, LineG); BackBtn();
        }

        void PChest()
        {
            Sheet("s_chest"); TopBar(); if (page != "chest") return; float[] x = { 33, 275, 501, 727 }, w = { 190, 177, 177, 182 };
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x[i], 714, w[i], 64); long s = ChestLeft(i); if (s == 0) { if (Btn(r, "Open Now", "b_green", true, 31)) OpenChest(i); Dot(r.xMax - 4, 540); }
                else { Nine(r, "white", 32, 31, new Color(1, 1, 1, .85f)); Icon(r.x + 30, r.center.y, 38, "i_time"); Txt(new Rect(r.x + 50, r.y, r.width - 62, 62), Clock(s), 32, Ink, None); }
            }
            TC(817, 1010, 50, 44, "1", White, LineG); if (Hot(new Rect(480, 970, 392, 84))) OpenMystic(); float[] rx = { 107, 260, 405, 547, 692, 841 }; for (int i = 0; i < 6; i++) TC(rx[i], 1293, 120, 34, i == 0 ? "x500" : i == 1 ? "x50" : "x2", Ink, None);
            TL(212, 1449, 74, 40, "x" + prog.keys, White, Line); Icon(388, 1449, 62, "i_gem"); TL(428, 1449, 100, 38, N(prog.gems), White, Line); TC(746, 1447, 196, 34, "Key: " + GEMS_KEY + " gems", ThemeData.Hex(0x4a1a10), None); if (Hot(new Rect(568, 1411, 296, 72))) BuyKey(); BackBtn();
        }

        void PAch()
        {
            Sheet("s_ach"); TopBar(); if (page != "ach") return; string[] tn = { "All", "Completed", "In Progress", "Locked" }, ti = { "i_trophy", "i_check", "i_time", "i_lock" }; float[] tx = { 18, 250, 480, 712 };
            for (int i = 0; i < 4; i++) { var r = new Rect(tx[i], 424, 218, 82); Pill(r, i == tab ? "t_on" : "t_off"); Icon(r.x + 42, r.center.y, 44, ti[i]); Txt(new Rect(r.x + 66, r.y, 140, 78), tn[i], 32, i == tab ? ThemeData.Hex(0x4a1a10) : White, i == tab ? None : Line); if (Hot(r)) tab = i; }
            int got = 0; for (int i = 0; i < 6; i++) if (GoalValue(i) >= Goals[i].need) got++; Fill(new Rect(190, 583, 572, 36), got / 6f); TC(476, 601, 300, 32, got + " / 6", White, LineG); TC(841, 583, 100, 40, got * 100 / 6 + "%", White, Line);
            for (int i = 0; i < 6; i++)
            {
                var g = Goals[i]; float y = 735 + 141.8f * i; int v = Mathf.Min(GoalValue(i), g.need); bool full = v >= g.need, locked = GoalLocked(i), done = prog.goalDone[i]; if (i == 5 && !locked) Icon(107, y - 2, 64, "i_star");
                TL(200, y - 40, 360, 42, g.name, Ink, None); TL(200, y - 4, 360, 30, locked ? "Opens after level " + COMBO_LEVEL : g.text, Violet, None); Track2(new Rect(199, y + 19, 352, 36), v / (float)g.need, N(v) + " / " + N(g.need), 29);
                Nine(new Rect(570, y - 54, 140, 108), "white", 20, 31, ThemeData.Hex(0xe3d2fa)); Icon(640, y - 20, 74, g.coins > 0 ? "i_coins" : "i_gem"); TC(640, y + 31, 124, 34, "x" + N(g.coins > 0 ? g.coins : g.gems), Ink, None); var b = new Rect(724, y - 35, 186, 70);
                if (done) { Icon(817, y - 20, 62, "i_check"); TC(817, y + 32, 180, 32, "Completed", LineG, None); } else if (full) { if (Btn(b, "Claim", "b_green", true, 38)) TakeGoal(i); Dot(b.xMax - 10, b.y + 6); } else if (locked) { Pill(b, "b_gray"); Icon(b.x + 38, y - 1, 42, "i_lock"); TC(b.x + 114, y, 120, 32, "Locked", White, Line); } else { Pill(b, "b_blue"); TC(817, y, 166, 32, "In Progress", White, Line); }
                if (tab == 1 && !full || tab == 2 && (full || locked) || tab == 3 && !locked) Nine(new Rect(16, y - 67, 908, 136), "white", 46, 31, new Color(.04f, .08f, .36f, .72f));
            }
            BackBtn(1512);
        }

        // ---------- pages on the empty purple panel ----------
        bool Panel(string title) { Sheet("s_panel"); TC(470, 502, 600, 84, title, Gold, LineP); if (Hot(new Rect(810, 396, 98, 98))) { Back(); return false; } return true; }
        void PSpin()
        {
            if (!Panel("Lucky Spin")) return; const float X = 470, Y = 965, D = 600; var m = GUI.matrix; if (Paint) { GUI.matrix = m * Matrix4x4.TRS(new Vector3(X, Y, 0), Quaternion.Euler(0, 0, wheelA), Vector3.one); GUI.DrawTexture(new Rect(-D / 2, -D / 2, D, D), Pic("wheel")); GUI.matrix = m; }
            Icon(X, Y - D / 2 + 14, 96, "pointer"); bool free = SpinFree(), run = wheelT >= 0; var r = new Rect(190, 1318, 560, 128); if (Btn(r, run ? "Good luck!" : free ? "Free Spin" : "Spin:  " + SPIN_GEMS + " gems", "b_big", !run, 58)) Spin();
            TC(X, 1290, 640, 30, free ? "One free spin every day" : "You have " + prog.gems + " gems", White, None);
        }
        static readonly string[] HowIcon = { "i_bubbles", "i_star", "i_time", "i_bomb", "i_gem", "i_heart" }, HowText = { "Drag to aim, release to shoot. Match 3 or more bubbles of one color to pop them.", "Use fewer shots to earn more stars, up to 3 in each level.", "The bubbles move down after some shots. Keep them above the red line!", "Fill the yellow bar by popping bubbles: then one power-up is free.", "15 gems buy a key for the Mystic Chest.", "A failed level costs one heart. A new heart comes every 20 minutes." };
        void PHow() { if (!Panel("How to Play")) return; for (int i = 0; i < 6; i++) { float y = 690 + 128 * i; Nine(new Rect(74, y - 58, 792, 116), "white", 30, 31, new Color(.42f, .2f, .82f, .75f)); Icon(142, y, 90, HowIcon[i]); Txt(new Rect(208, y - 54, 640, 108), HowText[i], 34, White, None, TextAnchor.MiddleLeft, true); } }

        // ---------- small windows ----------
        void DrawPopup()
        {
            GUI.enabled = true; float W = Screen.width, H = Screen.height, k = Mathf.Min(W / DW, H / DH); Frame(new Vector2((W - DW * k) / 2, (H - DH * k) / 2), k); Box(new Rect(-2000, -2000, 5000, 6000), new Color(.02f, .01f, .1f, .72f));
            var r = new Rect(110, 540, 720, 560); Nine(r, "white", 60, 31, ThemeData.Hex(0xffb61e)); Nine(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20), "white", 52, 31, ThemeData.Hex(0x5a1fae)); Icon(r.xMax - 24, r.y + 24, 96, "x");
            if (popup == "life")
            {
                int l = Lives(); TC(470, 620, 600, 66, l > 0 ? "Hearts" : "Out of hearts", Gold, LineP); for (int i = 0; i < 5; i++) Icon(230 + 120 * i, 745, 104, "i_heart", i < l ? White : new Color(.1f, .06f, .14f));
                TC(470, 860, 620, 38, l >= MAXL ? "All hearts are full" : "Next heart in " + LifeClock(), White, LineP); if (l < MAXL) { if (Btn(new Rect(210, 930, 520, 110), "Refill: " + LIFE_COST + " coins", "b_big", true, 48) && FillLives()) popup = null; } else if (Btn(new Rect(260, 930, 420, 110), "OK", "b_big", true, 52)) popup = null;
            }
            else if (popup == "reset" || popup == "undo")
            {
                bool un = popup == "undo"; var o = un ? OldSave() : prog; if (o == null) { popup = null; return; } TC(470, 620, 600, 60, un ? "Undo reset?" : "Reset progress?", Gold, LineP);
                TC(470, 712, 640, 40, un ? "Your saved progress comes back:" : "You will lose all of this:", White, LineP); TC(470, 772, 640, 46, "Level " + N(o.unlocked) + "   |   " + N(o.TotalStars()) + " stars   |   " + N(o.coins) + " coins", White, LineP);
                if (Btn(new Rect(190, 836, 560, 110), un ? "Bring it back" : "Keep my progress", "b_big", true, 48)) { if (un) UndoReset(); popup = null; } if (Btn(new Rect(310, 974, 320, 78), un ? "Not now" : "Reset all", "b_gray", true, 36)) { if (!un) ResetProgress(); popup = null; }
            }
            else
            {
                TC(470, 620, 600, 58, "Last week: rank #" + prog.lastRank, Gold, LineP); Icon(470, 750, 170, "i_trophy"); TC(470, 874, 640, 38, prog.lastRank == 1 ? "Champion! 1,000 coins + all boosters" : "Reward: " + RankCoins(prog.lastRank) + " coins", White, LineP); if (Btn(new Rect(260, 930, 420, 110), "Claim", "b_big", true, 52)) { TakeLeague(); popup = null; }
            }
            if (Hot(new Rect(r.xMax - 74, r.y - 26, 100, 100))) popup = null;
        }

        // ---------- pause, level complete, level failed ----------
        void DrawPause()
        {
            Sheet("s_pause"); bool on = popup == null; for (int i = 0; i < 2; i++) { bool m = i == 0 ? sfx.muted : !sfx.MusicOn; var r = new Rect(295 + 236 * i, 1158, 114, 114); if (m) Icon(r.xMax - 16, r.y + 18, 58, "x"); if (Hot(r, on)) { if (i == 0) { sfx.muted = !sfx.muted; PlayerPrefs.SetInt("bubble3d-mute", sfx.muted ? 1 : 0); PlayerPrefs.Save(); } else sfx.MusicOn = !sfx.MusicOn; } }
            if (Hot(new Rect(211, 724, 518, 134), on) || Hot(new Rect(720, 390, 96, 96), on)) Resume(); else if (Hot(new Rect(222, 878, 497, 120), on)) PlayLevel(level); else if (Hot(new Rect(222, 1016, 497, 122), on)) Go("levels");
        }
        void DrawWon()
        {
            Sheet("s_won"); bool on = popup == null; float[] sx = { 249, 389, 551 }, sy = { 647, 621, 647 };
            for (int i = 0; i < 3; i++) if (i >= cardStars) { var t = Pic("star" + i); Img(new Rect(sx[i], sy[i], t.width, t.height), t, new Color(.1f, .06f, .2f)); }
            TC(470, 826, 280, 40, "Level " + N(level), White, Line); TC(470, 940, 300, 68, N(score), Gold, LineP); if (wonBest) { var t = Pic("newbest"); Img(new Rect(647, 817, t.width, t.height), t); }
            var p = new List<string> { "i_coins" }; var v = new List<int> { wonCoins }; if (levelGems > 0) { p.Add("i_gem"); v.Add(levelGems); } if (wonItem >= 0) { p.Add(BI[wonItem]); v.Add(1); }
            for (int i = 0; i < p.Count; i++) { float x = 471 + (i - (p.Count - 1) / 2f) * 206; Icon(x, 1100, i == 0 ? 116 : 98, p[i]); TC(x, 1172, 180, 42, "+" + v[i], Brown, None); }
            if (Hot(new Rect(181, 1232, 580, 138), on)) { if (level >= Levels.TOTAL) Go("levels"); else StartPlay(level + 1); } else if (Hot(new Rect(116, 1388, 350, 120), on)) StartPlay(level); else if (Hot(new Rect(485, 1388, 346, 120), on)) Home();
        }
        void DrawLost()
        {
            Sheet("s_lost"); bool on = popup == null; TC(470, 787, 330, 48, "Level " + N(level), White, Line); Icon(482, 966, 92, "i_aim"); Two(482, 1054, 220, 31, "Stay Above", "the Red Line", Brown);
            if (moves <= 0 && prog.coins >= MORE_COST) { if (Btn(new Rect(236, 1181, 468, 64), "+5 shots:  " + MORE_COST + " coins", "b_yellow", on, 36)) { MoreShots(); return; } } else TC(470, 1206, 600, 36, whyText, White, Line);
            if (Hot(new Rect(160, 1250, 620, 136), on)) StartPlay(level); else if (Hot(new Rect(112, 1410, 350, 116), on)) Go("levels"); else if (Hot(new Rect(484, 1410, 350, 116), on)) Home();
        }
    }
}
