using UnityEngine;

// Wipes everything the player has earned, for a fresh run (used by the win screen's Replay button).
// Progress lives in two places:
//   PlayerPrefs - unlocked weapons/items/abilities (Unlock), boss intros already seen (BossIntroDialogue),
//                 inventory window positions (WindowManager).
//   statics     - the equipped loadout (Loadout) and active damage buffs (DamageModifiers).
// If you add new saved progress, reset it here too.
public static class GameProgress
{
    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Loadout.Clear();
        DamageModifiers.FlatBonus = 0;
    }
}
