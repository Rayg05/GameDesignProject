using UnityEditor;
using UnityEngine;

// Testing helper: makes every boss play its intro dialogue again.
public static class BossIntroMenu
{
    [MenuItem("Tools/Reset Boss Intro Dialogue")]
    static void ResetBossIntros()
    {
        BossIntroDialogue.ResetAll();
        Debug.Log("Boss intro dialogue reset: every boss will talk again before its next fight.");
    }
}
