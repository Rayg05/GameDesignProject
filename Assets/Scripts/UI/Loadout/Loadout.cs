using System;
using UnityEngine;

public static class Loadout
{
    // used for an item/ability/weapon that is true if its equipped
    public static bool IsEquipped(EquipmentData data) => data != null && Get(data.slotType) == data;

    //flag used whenever something changes
    public static event Action<SlotType, EquipmentData> Changed;

    //holds current equipment loadout 
    private static readonly EquipmentData[] equipped = new EquipmentData[3];

    public static EquipmentData Get(SlotType type) => equipped[(int)type];

    //true if at least one slot has something in it
    public static bool HasAnyEquipped()
    {
        foreach (EquipmentData data in equipped)
            if (data != null) return true;
        return false;
    }

    //equipes something to its slot
    public static void Equip(SlotType type, EquipmentData data)
    {
        if (data != null && !Unlock.IsUnlocked(data)) return;
        equipped[(int)type] = data;
        Changed?.Invoke(type, data);
    }

    //empties every slot (used when starting a new game)
    public static void Clear()
    {
        for (int i = 0; i < equipped.Length; i++)
        {
            if (equipped[i] == null) continue;
            equipped[i] = null;
            Changed?.Invoke((SlotType)i, null);
        }
    }

}