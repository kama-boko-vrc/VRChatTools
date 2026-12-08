#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Display language (Japanese / English) shared by every VRChatTools window.
/// Each call site passes both strings to Tr() instead of looking up keys in a translation table,
/// so every tool stays self-contained in its own single file.
/// </summary>
internal static class LocalizationUtility
{
    // The order must match LanguageDisplayNames, because the popup index is cast to this enum.
    public enum Language
    {
        Japanese,
        English,
    }

    public static readonly string[] LanguageDisplayNames = { "日本語", "English" };

    private const string PrefsKey = "VRChatTools.Language";

    // Tr() is called many times per OnGUI, so EditorPrefs is read once and the value is cached.
    private static Language? cachedLanguage;

    /// <summary>Raised after the language changes, for UI that OnGUI does not redraw (e.g. menu items).</summary>
    public static event Action LanguageChanged;

    public static Language CurrentLanguage
    {
        get
        {
            if (cachedLanguage == null)
            {
                int stored = EditorPrefs.GetInt(PrefsKey, (int)GetDefaultLanguage());
                cachedLanguage = Enum.IsDefined(typeof(Language), stored) ? (Language)stored : GetDefaultLanguage();
            }
            return cachedLanguage.Value;
        }
    }

    /// <summary>Call only when the user explicitly picks a language, because the choice is always saved.</summary>
    public static void SetLanguage(Language language)
    {
        // Saved even when it equals the cached value: EditorPrefs is shared with other open Unity instances,
        // which may have stored a different language since this one read it.
        EditorPrefs.SetInt(PrefsKey, (int)language);

        if (language == CurrentLanguage) return;

        cachedLanguage = language;
        LanguageChanged?.Invoke();

        // Other open tool windows would otherwise keep the old language until their next repaint.
        InternalEditorUtility.RepaintAllViews();
    }

    public static string Tr(string japanese, string english)
    {
        return CurrentLanguage == Language.Japanese ? japanese : english;
    }

    // Until the user picks a language, follow the OS so that non-Japanese users don't start with Japanese UI.
    private static Language GetDefaultLanguage()
    {
        return Application.systemLanguage == SystemLanguage.Japanese ? Language.Japanese : Language.English;
    }
}
#endif
