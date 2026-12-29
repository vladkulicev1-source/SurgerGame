using UnityEngine;

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Story/Dialogue")]
public class DialogueData : ScriptableObject
{
    public DialogueLine[] lines;
}

[System.Serializable]
public struct DialogueLine
{
    public string speakerName;
    [TextArea(3, 10)]
    public string text;
}
