using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameAction
{
    MoveLeft, MoveRight, Jump, Interact, Action, Heal, Attack, SuperAttack, Upgrades, Pause
}

public static class KeyBindings
{
    private static readonly KeyCode[] Defaults =
    {
        KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.E, KeyCode.F,
        KeyCode.Q, KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.Tab, KeyCode.Escape
    };

    public static event Action Changed;

    // несохранённые изменения; -1 означает «вернуть стандартную клавишу»
    private static readonly Dictionary<GameAction, int> pending = new Dictionary<GameAction, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() { pending.Clear(); }

    static string PrefKey(GameAction a) { return "Key_" + a; }

    public static bool HasPending { get { return pending.Count > 0; } }

    public static KeyCode Default(GameAction a) { return Defaults[(int)a]; }

    static int Effective(GameAction a)
    {
        int p;
        if (pending.TryGetValue(a, out p)) return p == -1 ? (int)Default(a) : p;
        return PlayerPrefs.GetInt(PrefKey(a), (int)Default(a));
    }

    public static KeyCode Get(GameAction a) { return (KeyCode)Effective(a); }

    public static bool IsCustom(GameAction a)
    {
        int p;
        if (pending.TryGetValue(a, out p)) return p != -1;
        return PlayerPrefs.HasKey(PrefKey(a));
    }

    // для игровых скриптов
    public static bool Down(GameAction a) { return Input.GetKeyDown(Get(a)); }
    public static bool Held(GameAction a) { return Input.GetKey(Get(a)); }
    public static bool Up(GameAction a) { return Input.GetKeyUp(Get(a)); }

    public static void Set(GameAction a, KeyCode k)
    {
        int old = Effective(a);
        // если клавиша занята другим действием, меняем их местами
        foreach (GameAction other in Enum.GetValues(typeof(GameAction)))
            if (other != a && Effective(other) == (int)k)
                pending[other] = old;

        pending[a] = (int)k;
        Prune();
        if (Changed != null) Changed();
    }

    // вернуть все клавиши к стандартным (применится после «Применить»)
    public static void ResetAll()
    {
        foreach (GameAction a in Enum.GetValues(typeof(GameAction)))
            pending[a] = -1;
        Prune();
        if (Changed != null) Changed();
    }

    // записать изменения в сохранение
    public static void Commit()
    {
        foreach (var kv in pending)
        {
            if (kv.Value == -1) PlayerPrefs.DeleteKey(PrefKey(kv.Key));
            else PlayerPrefs.SetInt(PrefKey(kv.Key), kv.Value);
        }
        pending.Clear();
        PlayerPrefs.Save();
        if (Changed != null) Changed();
    }

    // выбросить несохранённые изменения
    public static void DiscardPending()
    {
        if (pending.Count == 0) return;
        pending.Clear();
        if (Changed != null) Changed();
    }

    // убираем записи, которые совпадают с уже сохранённым состоянием
    static void Prune()
    {
        var remove = new List<GameAction>();
        foreach (var kv in pending)
        {
            bool has = PlayerPrefs.HasKey(PrefKey(kv.Key));
            if (kv.Value == -1 && !has) remove.Add(kv.Key);
            else if (kv.Value != -1 && has && PlayerPrefs.GetInt(PrefKey(kv.Key)) == kv.Value) remove.Add(kv.Key);
        }
        foreach (var a in remove) pending.Remove(a);
    }

    public static string Name(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.Mouse0: return "ЛКМ";
            case KeyCode.Mouse1: return "ПКМ";
            case KeyCode.Mouse2: return "СКМ";
            case KeyCode.Space: return "SPACE";
            case KeyCode.Tab: return "TAB";
            case KeyCode.Escape: return "ESC";
            case KeyCode.Return:
            case KeyCode.KeypadEnter: return "ENTER";
            case KeyCode.Backspace: return "BACKSPACE";
            case KeyCode.LeftShift: return "L-SHIFT";
            case KeyCode.RightShift: return "R-SHIFT";
            case KeyCode.LeftControl: return "L-CTRL";
            case KeyCode.RightControl: return "R-CTRL";
            case KeyCode.LeftAlt: return "L-ALT";
            case KeyCode.RightAlt: return "R-ALT";
            case KeyCode.UpArrow: return "UP";
            case KeyCode.DownArrow: return "DOWN";
            case KeyCode.LeftArrow: return "LEFT";
            case KeyCode.RightArrow: return "RIGHT";
        }
        string s = k.ToString();
        if (s.StartsWith("Alpha")) return s.Substring(5);
        if (s.StartsWith("Keypad")) return "NUM " + s.Substring(6);
        return s.ToUpper();
    }

    public static List<KeyCode> AllKeys()
    {
        var list = new List<KeyCode>();
        foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
        {
            if (k == KeyCode.None) continue;
            if (k.ToString().StartsWith("Joystick")) continue;
            list.Add(k);
        }
        return list;
    }
}