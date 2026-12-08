using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NPC : MonoBehaviour, Interactable
{
    public NPCDialogue dialogueData;
    public GameObject dialoguePanel;
    public TMP_Text dialogueText, nameText;
    public Image portraitImage;

    private int dialogueIndex;
    private bool isTyping, isDialogueActive;

    // The NPC whose dialogue box is open right now (null if none).
    public static NPC Talking { get; private set; }

    // Closes whatever conversation is open (used when the inventory opens over Neptune's).
    public static void EndActiveDialogue()
    {
        if (Talking != null) Talking.EndDialogue();
    }

    void Awake()
    {
        InteractPrompt.GetOrAdd(gameObject, "SPEAK");
    }

    void Start()
    {
        // Make sure the panel starts hidden even if it was left active in the scene
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    void OnDisable()
    {
        if (Talking == this) Talking = null;
    }

    public bool canInteract()
    {
        return !isDialogueActive;
    }

    public void interact()
    {
        // If no dialogue data or the game is paused and no dialogue is active
        if (dialogueData == null /*|| (PauseController.IsGamePaused && !isDialogueActive)*/)
            return;

        // No talking while the inventory is open (the box would cover the items).
        if (InventoryWindow.IsOpen)
            return;

        if (isDialogueActive)
        {
            NextLine();
        }
        else
        {
            StartDialogue();
        }
    }

    void StartDialogue()
    {
        isDialogueActive = true;
        dialogueIndex = 0;
        Talking = this;

        nameText.SetText(dialogueData.npcName);
        portraitImage.sprite = dialogueData.npcPortrait;

        // Each NPC can bring their own dialogue box art
        Image panelImage = dialoguePanel.GetComponent<Image>();
        if (panelImage != null && dialogueData.dialogueBox != null)
            panelImage.sprite = dialogueData.dialogueBox;

        dialoguePanel.SetActive(true);
        // Look is set in Assets/Resources/TextStyles.asset (after SetActive so TMP has its material)
        TextStyles.Apply(nameText, TextStyles.Kind.Name);
        TextStyles.Apply(dialogueText, TextStyles.Kind.Dialogue);
        //Pause controller set true here if we add it

        StartCoroutine(TypeLine());
    }

    void NextLine()
    {
        if (isTyping)
        {
            // Skip typing animation and show the full line
            StopAllCoroutines();
            dialogueText.SetText(dialogueData.dialogueLines[dialogueIndex]);
            isTyping = false;
        }
        else if (++dialogueIndex < dialogueData.dialogueLines.Length)
        {
            //If another line, type next line
            StartCoroutine(TypeLine());
        }
        else
        {
            EndDialogue();
        }
    }

    IEnumerator TypeLine()
    {
        isTyping = true;
        dialogueText.SetText("");
        foreach (char letter in dialogueData.dialogueLines[dialogueIndex])
        {
            dialogueText.text += letter;
            yield return new WaitForSeconds(dialogueData.typingSpeed);
        }

        isTyping = false;

    }

    public void endInteraction()
    {
        // Force the box closed if the player walks away mid-conversation
        if (isDialogueActive)
            EndDialogue();
    }

    public void EndDialogue()
    {
        StopAllCoroutines();
        isDialogueActive = false;
        if (Talking == this) Talking = null;
        dialogueText.SetText("");
        dialoguePanel.SetActive(false);
        //Pause controller would be set false here
    }

    
}