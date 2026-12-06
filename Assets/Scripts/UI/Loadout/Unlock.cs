using System;
using UnityEngine;

public static class Unlock
{
    public static event Action<EquipmentData> Unlocked;

    static string Key(EquipmentData data) => "unlocked_" + data.name;

    public static bool IsUnlocked(EquipmentData data) =>
        data != null && (data.unlockedByDefault || PlayerPrefs.GetInt(Key(data), 0) == 1);

    // Unlocks.cs
    public static void Unlocks(EquipmentData data)
    {
        Debug.Log($"Unlock called for {(data != null ? data.name : "NULL")} | already unlocked: {IsUnlocked(data)}");
        if (data == null || IsUnlocked(data)) return;
        PlayerPrefs.SetInt(Key(data), 1);
        PlayerPrefs.Save();
        Unlocked?.Invoke(data);
    }

    public static void Lock(EquipmentData data) 
    {
        if (data != null) PlayerPrefs.DeleteKey(Key(data));
    }
}