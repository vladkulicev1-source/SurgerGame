using UnityEngine;

public class IntroScene : MonoBehaviour
{
    [SerializeField] private DialogueData introDialogue;
    [SerializeField] private GameObject roomBackground;

    void Start()
    {
        if (roomBackground != null)
            roomBackground.SetActive(true);

        if (DialogueManager.Instance != null && introDialogue != null)
        {
            DialogueManager.Instance.OnDialogueEnd += FinishIntro;
            DialogueManager.Instance.StartDialogue(introDialogue);
        }
    }

    private void FinishIntro()
    {
        DialogueManager.Instance.OnDialogueEnd -= FinishIntro;

        if (roomBackground != null)
            roomBackground.SetActive(false);

        Debug.Log("Вступительная сцена завершена, игра началась.");
    }
}
