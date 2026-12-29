using UnityEngine;

public class NPCInteraction : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private DialogueData dialogue;
    
    [Header("UI Hint")]
    [SerializeField] private GameObject hintObject; // Объект с текстом "E" или спрайтом

    private bool isPlayerNearby;

    void Start()
    {
        if (hintObject != null) hintObject.SetActive(false);
    }

    void Update()
    {
        if (isPlayerNearby && !DialogueManager.IsActive)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (hintObject != null) hintObject.SetActive(false);
                DialogueManager.Instance.StartDialogue(dialogue);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = true;
            if (hintObject != null && !DialogueManager.IsActive)
            {
                hintObject.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = false;
            if (hintObject != null)
            {
                hintObject.SetActive(false);
            }
        }
    }
}
