using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    [Serializable]
    public class Progress
    {
        public int unlocked = 1;
        public int[] stars = new int[Levels.TOTAL + 2];
        public int[] best = new int[Levels.TOTAL + 2];
        // coins and stored boosters: bomb, rainbow, lightning, freeze, aim helper
        public int coins = 100; public int[] inv = { 1, 1, 1, 1, 1 };
        public int gems, chests, keys = 1; public long[] chestAt = new long[4]; public string spinDay = "";
        public int lives = 5; public long lifeAt;
        public int ball, gun; // chosen bubble set and launcher
        // numbers for the profile and the achievements
        public string name = "Player"; public int plays, wins, popped, boosts, bestCombo, bestStreak, trophies; public float playSec;
        public bool[] goalDone = new bool[6]; public List<int> worldDone = new List<int>();
        // daily gift: last day it was taken, and how many days in a row
        public string giftDay = ""; public int streak;
        // four missions of the day and the big reward for all of them
        public string missionDay = ""; public int[] mProg = new int[4]; public bool[] mDone = new bool[4]; public bool bigDone;
        // weekly league, and the result of the last finished week that was not shown yet
        public string week = ""; public int points, lastRank;
        const string Key = "bubble3d-prog";

        public static Progress Load()
        {
            try
            {
                if (PlayerPrefs.HasKey(Key))
                {
                    var p = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(Key));
                    if (p != null && p.unlocked > 0 && p.stars != null && p.best != null) { p.Fix(); return p; }
                }
            }
            catch (Exception) { }
            return new Progress();
        }
        // saves from older versions had fewer levels and no rewards: keep the progress, add what is missing
        public void Fix()
        {
            int old = stars.Length - 2;
            if (stars.Length < Levels.TOTAL + 2) Array.Resize(ref stars, Levels.TOTAL + 2);
            if (best.Length < Levels.TOTAL + 2) Array.Resize(ref best, Levels.TOTAL + 2);
            if (old > 0 && old < Levels.TOTAL && unlocked == old && stars[old] > 0) unlocked = old + 1;
            unlocked = Mathf.Clamp(unlocked, 1, Levels.TOTAL);
            if (inv == null) inv = new int[0]; int had = inv.Length; if (had != 5) { Array.Resize(ref inv, 5); for (int i = had; i < 5; i++) inv[i] = 1; }
            if (mProg == null || mProg.Length != 4 || mDone == null || mDone.Length != 4) { mProg = new int[4]; mDone = new bool[4]; missionDay = ""; }
            if (chestAt == null || chestAt.Length != 4) chestAt = new long[4]; if (goalDone == null || goalDone.Length != 6) goalDone = new bool[6]; if (worldDone == null) worldDone = new List<int>();
            if (string.IsNullOrEmpty(name)) name = "Player"; bestStreak = Mathf.Max(bestStreak, streak); trophies = Mathf.Max(trophies, points);
            if (wins == 0) for (int i = 1; i <= Levels.TOTAL; i++) if (stars[i] > 0) { wins++; plays++; } // saves from before these numbers were kept
        }
        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        // progress from before a reset
        public void SaveOld() { PlayerPrefs.SetString(Key + "-old", JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public static void DropOld() { PlayerPrefs.DeleteKey(Key + "-old"); PlayerPrefs.Save(); }
        public static Progress LoadOld() { try { var p = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(Key + "-old", "")); if (p != null && p.stars != null && p.best != null) { p.Fix(); return p; } } catch (Exception) { } return null; }
        public int TotalStars() { int t = 0; for (int i = 1; i <= Levels.TOTAL; i++) t += stars[i]; return t; }
    }
}
