// Things Neptune has to tell the player after a boss is beaten for the first time.
// BossHealth posts one when a boss dies; Neptune (NeptuneBossNews) shows a red "!" and says the matching
// lines the next time you talk to him, oldest news first.
// Saved in PlayerPrefs, so news waits until you talk to him (GameProgress.ResetAll clears it).
using UnityEngine;

public static class BossNews
{
    static string NewsKey(string boss) => "neptuneNews_" + boss;   // value = order it was posted in (1, 2, ...)
    static string BeatenKey(string boss) => "bossBeaten_" + boss;  // set on the first win only
    const string CounterKey = "neptuneNews_counter";

    // "Larissa_Boss" -> "Larissa"
    public static string KeyFor(Boss boss)
    {
        if (boss == null) return null;
        string n = boss.GetType().Name;
        return n.EndsWith("_Boss") ? n.Substring(0, n.Length - "_Boss".Length) : n;
    }

    // Called when a boss dies. Only the first win against each boss makes news (not rematches).
    public static void Post(string boss)
    {
        if (string.IsNullOrEmpty(boss) || PlayerPrefs.GetInt(BeatenKey(boss), 0) == 1) return;
        PlayerPrefs.SetInt(BeatenKey(boss), 1);
        int order = PlayerPrefs.GetInt(CounterKey, 0) + 1;
        PlayerPrefs.SetInt(CounterKey, order);
        PlayerPrefs.SetInt(NewsKey(boss), order);
        PlayerPrefs.Save();
    }

    public static bool IsPending(string boss) => PlayerPrefs.GetInt(NewsKey(boss), 0) > 0;

    // Of the given bosses, the one whose news is oldest and still waiting (null if none).
    public static string OldestPending(params string[] bosses)
    {
        string best = null;
        int bestOrder = int.MaxValue;
        foreach (string b in bosses)
        {
            int o = PlayerPrefs.GetInt(NewsKey(b), 0);
            if (o > 0 && o < bestOrder) { best = b; bestOrder = o; }
        }
        return best;
    }

    public static void Clear(string boss)
    {
        PlayerPrefs.DeleteKey(NewsKey(boss));
        PlayerPrefs.Save();
    }
}
