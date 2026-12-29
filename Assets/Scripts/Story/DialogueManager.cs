using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }
    public static bool IsActive { get; private set; }
    public event System.Action OnDialogueEnd;

    [Header("UI References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private float typingSpeed = 0.03f;

    private DialogueData currentDialogue;
    private int lineIndex;
    private bool isTyping;
    private Coroutine typingCoroutine;
    private PlayerMovement playerMovement;
    private PlayerAttack playerAttack;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        playerMovement = FindFirstObjectByType<PlayerMovement>();
        playerAttack = FindFirstObjectByType<PlayerAttack>();
    }

    void Update()
    {
        if (!IsActive) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (isTyping)
            {
                FinishLineImmediately();
            }
            else
            {
                NextLine();
            }
        }
    }

    public void StartDialogue(DialogueData data)
    {
        if (IsActive) return;

        currentDialogue = data;
        lineIndex = 0;
        IsActive = true;
        
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        
        // Отключаем движение и атаку игрока
        if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovement>();
        if (playerAttack == null) playerAttack = FindFirstObjectByType<PlayerAttack>();
        
        if (playerMovement != null) playerMovement.enabled = false;
        if (playerAttack != null) playerAttack.enabled = false;

        DisplayLine();
    }

    private void DisplayLine()
    {
        if (lineIndex >= currentDialogue.lines.Length)
        {
            EndDialogue();
            return;
        }

        nameText.text = currentDialogue.lines[lineIndex].speakerName;
        typingCoroutine = StartCoroutine(TypeText(currentDialogue.lines[lineIndex].text));
    }

    private IEnumerator TypeText(string text)
    {
        isTyping = true;
        dialogueText.text = "";
        foreach (char c in text.ToCharArray())
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }
        isTyping = false;
    }

    private void FinishLineImmediately()
    {
        StopCoroutine(typingCoroutine);
        dialogueText.text = currentDialogue.lines[lineIndex].text;
        isTyping = false;
    }

    private void NextLine()
    {
        lineIndex++;
        DisplayLine();
    }

    private void EndDialogue()
    {
        IsActive = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        // Включаем обратно
        if (playerMovement != null) playerMovement.enabled = true;
        if (playerAttack != null) playerAttack.enabled = true;

        OnDialogueEnd?.Invoke();
    }
}
