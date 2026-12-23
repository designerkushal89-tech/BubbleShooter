using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Everything around the levels: lives, coins, gems, daily gift, missions, achievements, chests, spin, weekly league.
    // All offline and without real money. League rivals are computer players and the screen says so.
    public partial class GameController
    {
        const int B_N = 5, GEMS_KEY = 15, MORE_COST = 100, LIFE_COST = 100, MAXL = 5, LIFE_SEC = 20 * 60;
        static readonly string[] BK = { "bomb", "rainbow", "fire", "freeze", "aim" }, BN = { "Bomb", "Rainbow", "Lightning", "Freeze", "Aim Helper" }, BI = { "i_bomb", "i_rainbow", "i_bolt", "i_ice", "i_aim" };
        static readonly int[] PRICE = { 120, 100, 160, 100, 80 };
        int levelGems, wonCoins, wonItem = -1, total; bool wonBest;

        // ---------- days and weeks ----------
        static string DayKey(DateTime d) { return d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); }
        static DateTime Monday(DateTime d) { return d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7)); }
        static int Seed(string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h & 0x7fffffff; }
        static long Now { get { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; } }
        static string Clock(long s) { s = Math.Max(0, s); return s >= 3600 ? s / 3600 + "h " + (s % 3600 / 60).ToString("00") + "m" : s / 60 + ":" + (s % 60).ToString("00"); }
        void CheckDay()
        {
            string day = DayKey(DateTime.Now), wk = DayKey(Monday(DateTime.Now)); bool ch = false;
            if (prog.missionDay != day) { prog.missionDay = day; prog.mProg = new int[4]; prog.mDone = new bool[4]; prog.bigDone = false; ch = true; }
            if (prog.week != wk) { if (prog.week != "" && prog.points > 0) prog.lastRank = 1 + Rivals(prog.week, 1).FindAll(r => r.Value > prog.points).Count; prog.week = wk; prog.points = 0; ch = true; }
            if (ch) prog.Save();
        }

        // ---------- lives: one is lost with a failed level, a new one comes every 20 minutes ----------
        int Lives()
        {
            if (prog.lives >= MAXL) return MAXL; long now = Now; if (prog.lifeAt > now) prog.lifeAt = now; // clock moved back
            int n = (int)((now - prog.lifeAt) / LIFE_SEC); if (n > 0) { prog.lives = Mathf.Min(MAXL, prog.lives + n); prog.lifeAt += (long)n * LIFE_SEC; } return prog.lives;
        }
        string LifeClock() { return Clock(prog.lifeAt + LIFE_SEC - Now); }
        void LoseLife() { int l = Lives(); if (l >= MAXL) prog.lifeAt = Now; prog.lives = Mathf.Max(0, l - 1); }
        bool FillLives() { if (Lives() >= MAXL || !Pay(LIFE_COST)) return false; prog.lives = MAXL; prog.Save(); sfx.Play("power"); return true; }
        bool Pay(int coins) { if (prog.coins < coins) { Toast("Not enough coins"); return false; } prog.coins -= coins; return true; }

        // ---------- daily gift ----------
        static readonly int[] GiftCoins = { 100, 0, 0, 0, 0, 500, 300 }, GiftGems = { 0, 10, 0, 0, 0, 0, 15 }, GiftItem = { -1, -1, 1, 0, 2, -1, B_N }; // B_N = one of each
        static readonly string[] GiftPic = { "i_coins", "i_gem", "i_rainbow", "i_bomb", "i_bolt", "i_coins", "i_star" };
        static string GiftText(int i) { return "x" + (GiftCoins[i] > 0 ? GiftCoins[i] : GiftGems[i] > 0 ? GiftGems[i] : 1); }
        bool GiftReady() { return string.CompareOrdinal(DayKey(DateTime.Now), prog.giftDay) > 0; }
        int GiftIndex() // the day that is next in the row of seven
        { bool row = prog.giftDay == DayKey(DateTime.Now.AddDays(-1)) || !GiftReady(); return row ? (GiftReady() ? prog.streak % 7 : (prog.streak + 6) % 7) : 0; }
        void TakeGift()
        {
            if (!GiftReady()) return; int i = GiftIndex(); prog.streak = i + 1; prog.bestStreak = Mathf.Max(prog.bestStreak, prog.streak); prog.giftDay = DayKey(DateTime.Now);
            Give(GiftCoins[i], GiftItem[i], GiftGems[i]);
        }
        void Give(int coins, int item, int gems = 0, int count = 1) { prog.coins += coins; prog.gems += gems; if (item == B_N) for (int i = 0; i < B_N; i++) prog.inv[i] += count; else if (item >= 0) prog.inv[item] += count; prog.Save(); sfx.Play("power"); }

        // ---------- missions ----------
        class Mission { public string type, text, icon; public int need, coins, gems; }
        static readonly Mission[] AllMissions = {
            new Mission { type = "pop", text = "Pop 200 Bubbles", need = 200, coins = 80, icon = "i_bubbles" }, new Mission { type = "fall", text = "Drop 40 Bubbles", need = 40, coins = 70, icon = "i_bubbles" },
            new Mission { type = "win", text = "Complete 3 Levels", need = 3, gems = 5, icon = "i_star" }, new Mission { type = "combo", text = "Make 5 Combos x3", need = 5, coins = 80, icon = "i_aim" },
            new Mission { type = "gem", text = "Collect 6 Gems", need = 6, coins = 70, icon = "i_gem" }, new Mission { type = "boost", text = "Use Power-ups 2 Times", need = 2, coins = 60, icon = "i_bolt" },
            new Mission { type = "star", text = "Earn 7 Stars", need = 7, gems = 5, icon = "i_star" }, new Mission { type = "ice", text = "Melt 10 Ice Bubbles", need = 10, coins = 60, icon = "i_ice" } };
        List<Mission> Today()
        { var pool = new List<Mission>(AllMissions); var r = new System.Random(Seed(prog.missionDay)); var l = new List<Mission>(); for (int i = 0; i < 4; i++) { int k = r.Next(pool.Count); l.Add(pool[k]); pool.RemoveAt(k); } return l; }
        List<Mission> today; string todayKey;
        List<Mission> Missions() { if (todayKey != prog.missionDay) { today = Today(); todayKey = prog.missionDay; } return today; }
        void Track(string type, int n = 1)
        {
            if (n <= 0) return; if (type == "pop") prog.popped += n; else if (type == "boost") prog.boosts += n; var m = Missions();
            for (int i = 0; i < 4; i++) if (m[i].type == type && prog.mProg[i] < m[i].need) { prog.mProg[i] = Mathf.Min(m[i].need, prog.mProg[i] + n); if (prog.mProg[i] == m[i].need) { string t = m[i].text; StartCoroutine(Delay(.8f, () => Toast("Mission done: " + t))); } }
        }
        int MissionsDone() { var m = Missions(); int n = 0; for (int i = 0; i < 4; i++) if (prog.mProg[i] >= m[i].need) n++; return n; }
        bool MissionReady() { var m = Missions(); for (int i = 0; i < 4; i++) if (!prog.mDone[i] && prog.mProg[i] >= m[i].need) return true; return BigReady(); }
        bool BigReady() { return !prog.bigDone && MissionsDone() == 4; }
        void TakeMission(int i) { var m = Missions()[i]; if (prog.mDone[i] || prog.mProg[i] < m.need) return; prog.mDone[i] = true; Give(m.coins, -1, m.gems); Toast(m.coins > 0 ? "+" + m.coins + " coins" : "+" + m.gems + " gems"); }
        void TakeBig() { if (!BigReady()) return; prog.bigDone = true; int it = UnityEngine.Random.Range(0, B_N); Give(200, it, 5); Toast("+200 coins, +5 gems, +1 " + BN[it]); }

        // ---------- achievements ----------
        class Goal { public string name, text; public int need, coins, gems; }
        static readonly Goal[] Goals = { new Goal { name = "Level Master", text = "Complete 50 levels", need = 50, coins = 1000 }, new Goal { name = "Bubble Blaster", text = "Pop 10,000 bubbles", need = 10000, gems = 100 }, new Goal { name = "Power-up Pro", text = "Use power-ups 100 times", need = 100, coins = 500 },
            new Goal { name = "Perfect Clear", text = "Complete 10 levels with 3 stars", need = 10, gems = 50 }, new Goal { name = "Daily Player", text = "Take the daily reward 7 days in a row", need = 7, coins = 300 }, new Goal { name = "Combo King", text = "Make a combo of 15 or more", need = 15, gems = 200 } };
        const int COMBO_LEVEL = 20; // the last goal opens after this level
        int[] starCount; // levels with 1+, 3 stars and all stars; counted when a page opens
        void CountStars() { int a = 0, b = 0, c = 0; for (int i = 1; i <= Levels.TOTAL; i++) { int s = prog.stars[i]; if (s > 0) a++; if (s == 3) b++; c += s; } starCount = new[] { a, b, c }; }
        int GoalValue(int i) { if (starCount == null) CountStars(); return i == 0 ? starCount[0] : i == 1 ? prog.popped : i == 2 ? prog.boosts : i == 3 ? starCount[1] : i == 4 ? prog.bestStreak : prog.bestCombo; }
        bool GoalLocked(int i) { return i == 5 && prog.unlocked <= COMBO_LEVEL && prog.bestCombo < Goals[5].need; }
        bool GoalReady() { for (int i = 0; i < 6; i++) if (!prog.goalDone[i] && GoalValue(i) >= Goals[i].need) return true; return false; }
        void TakeGoal(int i) { var g = Goals[i]; if (prog.goalDone[i] || GoalValue(i) < g.need) return; prog.goalDone[i] = true; Give(g.coins, -1, g.gems); Toast(g.coins > 0 ? "+" + N(g.coins) + " coins" : "+" + g.gems + " gems"); }

        // ---------- treasure chests ----------
        static readonly int[] ChestSec = { 1800, 7200, 28800, 86400 }, ChestCoins = { 20, 50, 120, 250 };
        long ChestLeft(int i) { long now = Now; if (prog.chestAt[i] > now + ChestSec[i]) prog.chestAt[i] = now + ChestSec[i]; return Math.Max(0, prog.chestAt[i] - now); } // also when the clock was moved
        void OpenChest(int i)
        {
            if (ChestLeft(i) > 0) return; prog.chestAt[i] = Now + ChestSec[i]; int it = i < 2 ? -1 : UnityEngine.Random.Range(0, B_N), g = i == 3 ? 5 : 0; Give(ChestCoins[i], it, g);
            Toast("+" + ChestCoins[i] + " coins" + (g > 0 ? ", +5 gems" : "") + (it >= 0 ? ", +1 " + BN[it] : ""));
        }
        void OpenMystic()
        {
            if (prog.keys < 1) { Toast("You need a key"); return; } prog.keys--; prog.chests++; int k = UnityEngine.Random.Range(0, 6);
            if (k == 0) { Give(500, -1); Toast("Treasure! +500 coins"); } else if (k == 1) { Give(0, -1, 50); Toast("Treasure! +50 gems"); } else { int it = new[] { 1, 0, 2, 3 }[k - 2]; Give(0, it, 0, 2); Toast("Treasure! +2 " + BN[it]); }
        }
        void BuyKey() { if (prog.gems < GEMS_KEY) { Toast("A key costs " + GEMS_KEY + " gems"); return; } prog.gems -= GEMS_KEY; prog.keys++; prog.Save(); sfx.Play("power"); Toast("+1 key"); }

        // ---------- lucky spin: one free turn a day, more for gems ----------
        const int SPIN_GEMS = 5; float wheelA, wheelFrom, wheelTo, wheelT = -1; int wheelPrize;
        bool SpinFree() { return string.CompareOrdinal(DayKey(DateTime.Now), prog.spinDay) > 0; }
        void Spin()
        {
            if (wheelT >= 0) return; if (SpinFree()) prog.spinDay = DayKey(DateTime.Now); else if (prog.gems >= SPIN_GEMS) prog.gems -= SPIN_GEMS; else { Toast("Come back tomorrow for a free spin"); return; }
            wheelPrize = UnityEngine.Random.Range(0, 8); SpinPrize(wheelPrize); // given at once, so closing the game cannot lose it
            wheelFrom = Mathf.Repeat(wheelA, 360); wheelTo = 360 * 5 - wheelPrize * 45 + UnityEngine.Random.Range(-15f, 15f); wheelT = 0; sfx.Play("swap");
        }
        void SpinPrize(int i) { prog.coins += i == 0 ? 50 : i == 2 ? 100 : i == 4 ? 200 : 0; if (i == 3) prog.gems += 5; if (i == 6) prog.keys++; if (i == 1) prog.inv[0]++; if (i == 5) prog.inv[1]++; if (i == 7) prog.inv[2]++; prog.Save(); }
        static readonly string[] SpinText = { "+50 coins", "+1 Bomb", "+100 coins", "+5 gems", "+200 coins", "+1 Rainbow", "+1 key", "+1 Lightning" };
        void UpdateSpin(float dt) { if (wheelT < 0) return; wheelT += dt / 3.6f; float q = Mathf.Clamp01(wheelT); wheelA = Mathf.Lerp(wheelFrom, wheelTo, 1 - Mathf.Pow(1 - q, 3)); if (q >= 1) { wheelT = -1; sfx.Play("win"); Toast("You won " + SpinText[wheelPrize] + "!"); } }

        // ---------- all 60 stars of a world ----------
        int WorldStars(int w) { int s = 0; for (int i = 1; i <= 20; i++) s += prog.stars[w * 20 + i]; return s; }
        bool WorldReady(int w) { return WorldStars(w) >= 60 && !prog.worldDone.Contains(w); }
        void TakeWorld(int w) { if (!WorldReady(w)) return; prog.worldDone.Add(w); Give(500, -1, 20); Toast("+500 coins, +20 gems"); }

        // ---------- weekly league ----------
        static readonly string[] Names = { "Max", "Luna", "Leo", "Ruby", "Oscar", "Mia", "Rocky", "Daisy", "Finn", "Coco", "Milo", "Bella", "Ziggy", "Nova", "Toby", "Pearl", "Archie", "Olive", "Sunny" };
        static List<KeyValuePair<string, int>> Rivals(string wk, float part)
        {
            var r = new System.Random(Seed(wk) + 5); var l = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < Names.Length; i++) { float end = 40 + 45 * i + r.Next(40), early = .7f + .6f * (float)r.NextDouble(); l.Add(new KeyValuePair<string, int>(Names[(i * 7 + Seed(wk)) % Names.Length], Mathf.RoundToInt(end * Mathf.Pow(Mathf.Clamp01(part), early)))); }
            return l;
        }
        float WeekPart() { return (float)((DateTime.Now - Monday(DateTime.Now)).TotalDays / 7); }
        static int RankCoins(int rank) { return rank == 1 ? 1000 : rank <= 3 ? 500 : rank <= 10 ? 200 : 50; }
        void TakeLeague() { int c = RankCoins(prog.lastRank); int it = prog.lastRank == 1 ? B_N : -1; prog.lastRank = 0; Give(c, it); }
        List<KeyValuePair<string, int>> board; float boardT = -9; int boardPts;
        int Board() // sorted list with the player in it; returns the player's place, from 0
        {
            if (board == null || clock - boardT > 5 || boardPts != prog.points) { board = Rivals(prog.week, WeekPart()); board.Add(new KeyValuePair<string, int>("", prog.points)); board.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : a.Key == "" ? -1 : b.Key == "" ? 1 : string.CompareOrdinal(a.Key, b.Key)); boardT = clock; boardPts = prog.points; }
            return board.FindIndex(b => b.Key == "");
        }

        // ---------- special bubbles: gem (collect) and bolt (clears its whole row) ----------
        Material gemMat, boltMat;
        void PlaceItems(int lv)
        {
            levelGems = 0; if (lv < 3) return; var r = new System.Random(lv * 131 + 7); var free = AllCells().FindAll(c => grid[c[0]][c[1]].kind != "stone");
            int gems = lv % 5 == 0 ? 3 : 2, bolts = lv < 22 ? 0 : lv % 5 == 0 ? 2 : 1;
            for (int i = 0; i < gems + bolts && free.Count > 0; i++) { int k = r.Next(free.Count); var c = free[k]; free.RemoveAt(k); SetItem(grid[c[0]][c[1]], i < gems ? "gem" : "bolt"); }
        }
        void SetItem(Cell b, string item)
        {
            if (gemMat == null) { gemMat = GlowMat(Pic("i_gem"), Color.white, 2990); boltMat = GlowMat(Pic("i_bolt"), Color.white, 2990); }
            b.item = item; b.tag = Glow("Item", item == "gem" ? gemMat : boltMat, dynRoot); b.tag.transform.localScale = Vector3.one * 1.3f; b.tag.transform.position = b.go.transform.position + new Vector3(0, 0, -.05f);
        }
        void TakeItem(Cell b, int row)
        {
            if (b.item == null) return; string it = b.item; b.item = null; Kill(b.tag); var p = b.go.transform.position;
            if (it == "gem") { levelGems++; prog.gems++; Track("gem"); Ring(p, 5, .4f, new Color(1, .6f, 1)); for (int i = 0; i < 8; i++) { float a = i * .785f; Star(p, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 8, 1, Color.white); } sfx.Play("rainbow"); return; }
            sfx.Play("fire"); shake = Mathf.Max(shake, .3f); for (int i = 0; i < 12; i++) Soft("puff", new Vector3(LEFT + 1.5f * i + .75f, p.y, 0), 3.4f, .3f + .02f * Mathf.Abs(i - 6), new Color(1, .95f, .45f, 1), Vector3.zero, -1.7f);
            for (int c = 0; c < ColsIn(row); c++) if (PopCell(row, c)) boltPops++;
        }
        int boltPops;

        // ---------- win and lose ----------
        int WinRewards(int st, bool first)
        {
            int c = 15 + 10 * st + 5 * levelGems + (first ? 10 : 0), pts = 10 + 5 * st + (first ? 10 : 0); prog.coins += c; prog.points += pts; prog.trophies += pts; prog.wins++;
            wonItem = -1; if (charge >= POWER_NEED) { wonItem = UnityEngine.Random.Range(0, B_N); prog.inv[wonItem]++; } // unused power is kept
            Track("win"); Track("star", st); starCount = null; return c;
        }
        void MoreShots() { if (prog.coins < MORE_COST) return; prog.coins -= MORE_COST; prog.lives = Mathf.Min(MAXL, prog.lives + 1); prog.Save(); moves += 5; cardUp = false; state = St.Play; sfx.Play("power"); Toast("+5 shots!"); UpdateGuide(); }
    }
}
