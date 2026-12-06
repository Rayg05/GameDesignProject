using UnityEngine;

public class BossReward : MonoBehaviour
{
    [SerializeField] EquipmentData[] rewards;

    // BossReward.cs
    public void Grant()
    {
        Debug.Log($"BossReward.Grant called, {rewards.Length} rewards", this);
        foreach (EquipmentData reward in rewards) Unlock.Unlocks(reward);
    }

    [ContextMenu("Test Grant")]
    void TestGrant() => Grant();
}