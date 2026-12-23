using System;
using UnityEngine;

namespace Bubble3D
{
    [Serializable]
    public class Progress
    {
        public int unlocked = 1;
        public int[] stars = new int[Levels.TOTAL + 2];
        public int[] best = new int[Levels.TOTAL + 2];
        const string Key = "bubble3d-prog";

        public static Progress Load()
        {
            try
            {
                if (PlayerPrefs.HasKey(Key))
                {
                    var p = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(Key));
                    if (p != null && p.unlocked > 0 && p.stars != null && p.stars.Length >= Levels.TOTAL + 2) return p;
                }
            }
            catch (Exception) { }
            return new Progress();
        }
        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public int TotalBest() { int t = 0; for (int i = 1; i <= Levels.TOTAL; i++) t += best[i]; return t; }
    }
}
