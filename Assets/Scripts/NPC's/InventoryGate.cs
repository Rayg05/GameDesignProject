using TMPro;
using UnityEngine;

public class InventoryGate : MonoBehaviour
{
    public static bool CanOpen { get; private set; }

    [SerializeField] GameObject prompt;
    [SerializeField] GameObject dialoguePanel;
    [SerializeField] TMP_Text npcNameText;
    [SerializeField] string requiredNpcName = "Neptune";

    void Update()
    {
        CanOpen = dialoguePanel.activeInHierarchy
                  && npcNameText.text == requiredNpcName;

        prompt.SetActive(CanOpen && !InventoryWindow.IsOpen);
    }

    void OnDisable()
    {
        CanOpen = false;
    }
}