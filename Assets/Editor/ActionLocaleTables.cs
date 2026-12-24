using System.Collections.Generic;
using System.IO;
using Unity.Localization;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ActionLocaleTables {
    const string Folder = "Assets/Localization";
    const string SettingsPath = "Assets/Localization/LocalizationSettings.asset";
    const string CollectionName = "Actions";

    static ActionLocaleTables() {
        EditorApplication.delayCall += Ensure;
    }

    [MenuItem("Atlantica/Ensure Action Locale Tables")]
    public static void Ensure() {
        bool wrote = false;
        LocalizationSettings settings = LocalizationEditorSettings.ActiveSettings;
        if (settings == null) {
            settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
            if (settings != null) {
                LocalizationEditorSettings.ActiveSettings = settings;
            }
            else {
                EnsureFolder(Folder);
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                LocalizationEditorSettings.ActiveSettings = settings;
                wrote = true;
            }
        }

        if (settings == null) {
            return;
        }

        Locale english = EnsureLocale(settings, "en", "English", ref wrote);
        Locale spanish = EnsureLocale(settings, "es", "Spanish", ref wrote);
        if (settings.ProjectLocale != english) {
            settings.ProjectLocale = english;
            EditorUtility.SetDirty(settings);
            wrote = true;
        }

        ResourceTableCollection collection = LocalizationEditorSettings.GetCollection(CollectionName);
        if (collection == null) {
            IReadOnlyList<ResourceTableCollection> collections = LocalizationEditorSettings.GetCollections();
            if (collections != null) {
                for (int i = 0; i < collections.Count; i++) {
                    if (collections[i] != null && collections[i].TableCollectionName == CollectionName) {
                        collection = collections[i];
                        break;
                    }
                }
            }
        }

        if (collection == null) {
            EnsureFolder(Folder);
            collection = LocalizationEditorSettings.CreateCollection(Folder, CollectionName);
            wrote = true;
        }

        if (collection == null) {
            if (wrote) {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            return;
        }

        ResourceTable englishTable = LocalizationEditorSettings.AddTable(collection, english);
        ResourceTable spanishTable = LocalizationEditorSettings.AddTable(collection, spanish);
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack",
            false,
            "Attack",
            "Ataque"
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Damage",
            true,
            "Deal {0} damage.",
            "Inflige {0} de daño."
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Mode.Melee",
            false,
            "Melee: hits a living enemy with no living unit in front in the same column.",
            "Cuerpo a cuerpo: golpea a un enemigo vivo sin una unidad viva delante en la misma columna."
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Mode.Ranged",
            false,
            "Ranged: hits any living enemy.",
            "A distancia: golpea a cualquier enemigo vivo."
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Range",
            true,
            "Range: {0}",
            "Alcance: {0}"
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Range.Single",
            false,
            "Single",
            "Simple"
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Range.Vertical2",
            false,
            "Vertical 2",
            "Vertical 2"
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Attack.Range.Vertical3",
            false,
            "Vertical 3",
            "Vertical 3"
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Move",
            false,
            "Move\nMove to an empty cell on your grid, or swap places with a living ally.",
            "Mover\nMuévete a una celda vacía de tu formación, o intercambia el lugar con un aliado vivo."
        );
        wrote |= EnsureEntries(
            collection,
            englishTable,
            spanishTable,
            "Skill",
            false,
            "Skill\nA special action. Not yet available.",
            "Habilidad\nUna acción especial. Aún no disponible."
        );

        if (wrote) {
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(collection);
            if (collection.SharedData != null) {
                EditorUtility.SetDirty(collection.SharedData);
            }

            if (englishTable != null) {
                EditorUtility.SetDirty(englishTable);
            }

            if (spanishTable != null) {
                EditorUtility.SetDirty(spanishTable);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    static Locale EnsureLocale(LocalizationSettings settings, string code, string name, ref bool wrote) {
        Locale locale = settings.GetLocale(new LocaleIdentifier(code));
        if (locale != null) {
            return locale;
        }

        locale = new Locale(code, name);
        settings.AddLocale(locale);
        EditorUtility.SetDirty(settings);
        wrote = true;
        return locale;
    }

    static bool EnsureEntries(
        ResourceTableCollection collection,
        ResourceTable englishTable,
        ResourceTable spanishTable,
        string key,
        bool isSmart,
        string english,
        string spanish
    ) {
        bool wrote = false;
        if (collection.SharedData != null && collection.SharedData.GetEntry(key) == null) {
            LocalizationEditorSettings.CreateStringEntry(collection, key);
            wrote = true;
        }

        wrote |= EnsureValue(englishTable, key, english, isSmart);
        wrote |= EnsureValue(spanishTable, key, spanish, isSmart);
        return wrote;
    }

    static bool EnsureValue(ResourceTable table, string key, string value, bool isSmart) {
        if (table == null) {
            return false;
        }

        IStringEntry existing = table.GetEntry(key) as IStringEntry;
        if (existing != null && !string.IsNullOrEmpty(existing.Value)) {
            return false;
        }

        table.AddStringEntry(key, value, isSmart);
        EditorUtility.SetDirty(table);
        return true;
    }

    static void EnsureFolder(string path) {
        if (AssetDatabase.IsValidFolder(path)) {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
