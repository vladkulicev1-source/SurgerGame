using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveConfirmDialog : MonoBehaviour
{
    [SerializeField] private Button saveButton;
    [SerializeField] private Button discardButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TMP_Text message;

    private Action onSave, onDiscard;

    void Awake()
    {
        if (saveButton != null) saveButton.onClick.AddListener(() => Finish(onSave));
        if (discardButton != null) discardButton.onClick.AddListener(() => Finish(onDiscard));
        if (cancelButton != null) cancelButton.onClick.AddListener(() => Finish(null));
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Finish(null);   // Esc = остаться в настройках
    }

    public void Show(Action save, Action discard)
    {
        onSave = save;
        onDiscard = discard;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    void Finish(Action action)
    {
        gameObject.SetActive(false);
        if (action != null) action();
    }
}