using UnityEngine;

// Wipes everything the player has earned, for a fresh run (used by the win screen's Replay button).
// Progress lives in two places:
//   PlayerPrefs - unlocked weapons/items/abilities (Unlock), inventory window positions (WindowManager).
//   statics     - the equipped loadout (Loadout), active damage buffs (DamageModifiers),
//                 and how many times you've met each boss (BossIntroDialogue).
// If you add new saved progress, reset it here too.
public static class GameProgress
{
    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Loadout.Clear();
        BossIntroDialogue.ResetAll(); // boss meeting counts (kept in memory, not PlayerPrefs)
        DamageModifiers.FlatBonus = 0;
    }
}
