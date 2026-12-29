using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class HelpButtonBuilder
{
    const string SpritePath = "Assets/Sprites/Menu/HelpButton.png";

    [MenuItem("Tools/Создать кнопку справки")]
    static void Create()
    {
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) { Debug.LogWarning("В сцене нет Canvas."); return; }

        // настройки картинки
        var imp = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (imp == null) { Debug.LogWarning("Не найдена картинка " + SpritePath); return; }
        imp.textureType = TextureImporterType.Sprite;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);

        // удаляем прошлую кнопку, если была
        var old = canvas.transform.Find("HelpButton");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var go = new GameObject("HelpButton",
            typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(HelpButton));
        Undo.RegisterCreatedObjectUndo(go, "Создать кнопку справки");
        go.transform.SetParent(canvas.transform, false);

        // правый верхний угол
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(96f, 96f);
        rt.anchoredPosition = new Vector2(-40f, -40f);

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.raycastTarget = true;
        img.color = new Color(0.45f, 0.45f, 0.45f, 1f);

        go.transform.SetAsLastSibling();   // поверх остальных
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("Кнопка справки создана в правом верхнем углу. Сохрани сцену (Ctrl+S).");
    }
}