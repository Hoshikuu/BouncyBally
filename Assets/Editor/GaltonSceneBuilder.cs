using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

/// <summary>Sincroniza ScriptableObjects del proyecto con BouncyBallySettings y la escena activa, y limpia referencias al borrar.</summary>
public static class GaltonSceneBuilder
{
    public const string SettingsPath = "Assets/Resources/BouncyBallySettings.asset";

    [MenuItem("Tools/Bouncy Bally/Sync All")]
    public static void Sync()
    {
        BouncyBallySettings settings = LoadOrCreateSettings();
        RepairIds();
        BallDefinition[] balls = Load<BallDefinition>();
        SkillDefinition[] skills = Load<SkillDefinition>();
        PinModifierDefinition[] modifiers = Load<PinModifierDefinition>();
        ChallengeDefinition[] challenges = Load<ChallengeDefinition>();
        GachaDefinition[] gachas = Load<GachaDefinition>();
        BatchEffectDefinition[] effects = Load<BatchEffectDefinition>();

        Assign(settings, o =>
        {
            SetArray(o, "balls", balls); SetArray(o, "skills", skills); SetArray(o, "modifiers", modifiers);
            SetArray(o, "challenges", challenges); SetArray(o, "gachas", gachas); SetArray(o, "batchEffects", effects);
        });
        SyncSkillTree(settings, balls, skills);
        SyncBatchChoices(balls, effects);
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static BouncyBallySettings LoadOrCreateSettings()
    {
        BouncyBallySettings s = AssetDatabase.LoadAssetAtPath<BouncyBallySettings>(SettingsPath);
        if (s != null) return s;
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
        s = ScriptableObject.CreateInstance<BouncyBallySettings>();
        AssetDatabase.CreateAsset(s, SettingsPath);
        AssetDatabase.SaveAssets();
        return s;
    }

    public static T[] Load<T>() where T : ScriptableObject =>
        AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<T>)
            .Where(a => a != null).OrderBy(a => a.name, StringComparer.OrdinalIgnoreCase).ToArray();

    public static void RepairIds()
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Ensure<T>(Func<T, string> get, Action<T, string> set) where T : ScriptableObject
        {
            foreach (T item in Load<T>())
            {
                string id = get(item);
                if (!string.IsNullOrWhiteSpace(id) && used.Add(id)) continue;
                string next;
                do { next = GUID.Generate().ToString().Substring(0, 8); } while (!used.Add(next));
                Undo.RecordObject(item, "Repair ID");
                set(item, next);
                EditorUtility.SetDirty(item);
            }
        }
        Ensure<PinModifierDefinition>(x => x.id, (x, v) => x.id = v);
        Ensure<ChallengeDefinition>(x => x.id, (x, v) => x.id = v);
        Ensure<GachaDefinition>(x => x.id, (x, v) => x.id = v);
        Ensure<RewardDefinition>(x => x.id, (x, v) => x.id = v);
        Ensure<BatchEffectDefinition>(x => x.id, (x, v) => x.id = v);
    }

    public static void SyncNodeRect(SkillNodeUI node, SkillDefinition skill, BouncyBallySettings settings)
    {
        if (node == null || skill == null || node.Rect == null) return;
        node.Rect.anchorMin = node.Rect.anchorMax = skill.Position;
        node.Rect.anchoredPosition = Vector2.zero;
        if (settings != null) node.Rect.sizeDelta = new Vector2(settings.nodeSize, settings.nodeSize);
        node.gameObject.name = string.IsNullOrWhiteSpace(skill.Title) ? skill.name : skill.Title;
        Assign(node, o => o.FindProperty("skill").objectReferenceValue = skill);
    }

    public static void DeleteAsset(Object asset)
    {
        if (asset == null) return;
        foreach (SkillDefinition s in Load<SkillDefinition>().Where(x => x != asset))
            Assign(s, o => { ClearRef(o.FindProperty("prerequisite"), asset); ClearRef(o.FindProperty("unlockBall"), asset); ClearRef(o.FindProperty("unlockEffect"), asset); ClearRef(o.FindProperty("targetEffect"), asset); RemoveArrayRef(o.FindProperty("targetBalls"), asset); });
        foreach (ChallengeDefinition c in Load<ChallengeDefinition>().Where(x => x != asset && x.requiredSkill == asset))
            Assign(c, o => o.FindProperty("requiredSkill").objectReferenceValue = null);
        foreach (GachaDefinition g in Load<GachaDefinition>().Where(x => x != asset))
            Assign(g, o => { ClearRef(o.FindProperty("requiredSkill"), asset); RemoveArrayRef(o.FindProperty("rewards"), asset); });
        foreach (RewardDefinition r in Load<RewardDefinition>().Where(x => x != asset))
            Assign(r, o => { ClearRef(o.FindProperty("modifier"), asset); ClearRef(o.FindProperty("ball"), asset); });

        if (asset is BallDefinition ball && ball.Prefab != null && !ball.Prefab.name.Equals("Basic", StringComparison.OrdinalIgnoreCase))
        {
            string prefabPath = AssetDatabase.GetAssetPath(ball.Prefab);
            if (!Load<BallDefinition>().Any(b => b != ball && b.Prefab == ball.Prefab) && !string.IsNullOrEmpty(prefabPath))
                AssetDatabase.MoveAssetToTrash(prefabPath);
        }
        string path = AssetDatabase.GetAssetPath(asset);
        if (!string.IsNullOrEmpty(path)) AssetDatabase.MoveAssetToTrash(path);
        Sync();
    }

    private static void SyncSkillTree(BouncyBallySettings settings, BallDefinition[] balls, SkillDefinition[] skills)
    {
        SkillTreeController tree = FindInScene<SkillTreeController>();
        if (tree == null) return;
        SerializedObject so = new SerializedObject(tree);
        SetArray(so, "balls", balls); SetArray(so, "skills", skills);
        RectTransform graph = so.FindProperty("graph").objectReferenceValue as RectTransform;
        if (graph != null)
        {
            if (settings != null) graph.sizeDelta = settings.graphSize;
            SkillNodeUI[] existing = graph.GetComponentsInChildren<SkillNodeUI>(true);
            SkillNodeUI template = existing.FirstOrDefault(n => n.HasSceneReferences);
            var map = new Dictionary<SkillDefinition, SkillNodeUI>();
            var valid = new HashSet<SkillDefinition>(skills);
            foreach (SkillNodeUI n in existing)
            {
                if (n.Skill == null || !valid.Contains(n.Skill) || map.ContainsKey(n.Skill)) Object.DestroyImmediate(n.gameObject);
                else map[n.Skill] = n;
            }
            if (template != null || existing.Length > 0)
            {
                foreach (SkillDefinition s in skills)
                {
                    if (!map.TryGetValue(s, out SkillNodeUI node))
                    {
                        SkillNodeUI src = template != null ? template : graph.GetComponentInChildren<SkillNodeUI>(true);
                        if (src == null) break;
                        node = Object.Instantiate(src.gameObject, graph).GetComponent<SkillNodeUI>();
                        map[s] = node;
                    }
                    SyncNodeRect(node, s, settings);
                }
            }
            SetArray(so, "nodeViews", skills.Where(map.ContainsKey).Select(s => map[s]).ToArray());
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tree);
    }

    private static void SyncBatchChoices(BallDefinition[] balls, BatchEffectDefinition[] effects)
    {
        BatchConfigurationUI ui = FindInScene<BatchConfigurationUI>();
        if (ui == null) return;
        SerializedObject so = new SerializedObject(ui);
        BallDefinition[] selectableBalls = balls.Where(b => b != null && !b.RandomOnly).ToArray();
        SyncChoiceList(so.FindProperty("choices"), "ball", selectableBalls, (el, item) => el.FindPropertyRelative("ball").objectReferenceValue = item);
        SyncChoiceList(so.FindProperty("effectChoices"), "effect", effects, (el, item) => el.FindPropertyRelative("effect").objectReferenceValue = item);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ui);
    }

    private static void SyncChoiceList<T>(SerializedProperty list, string refField, T[] items, Action<SerializedProperty, T> bind) where T : ScriptableObject
    {
        if (list == null) return;
        Button templateBtn = null; string idSubPath = null;
        var spares = new List<(Button btn, TMP_Text lbl, Image id)>();
        var map = new Dictionary<T, (Button btn, TMP_Text lbl, Image id)>();
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty el = list.GetArrayElementAtIndex(i);
            T key = el.FindPropertyRelative(refField).objectReferenceValue as T;
            Button btn = el.FindPropertyRelative("button").objectReferenceValue as Button;
            TMP_Text lbl = el.FindPropertyRelative("label").objectReferenceValue as TMP_Text;
            Image id = el.FindPropertyRelative("identity").objectReferenceValue as Image;
            if (templateBtn == null && btn != null) { templateBtn = btn; if (id != null && id.transform != btn.transform) idSubPath = AnimationUtility.CalculateTransformPath(id.transform, btn.transform); }
            if (key != null && Array.IndexOf(items, key) >= 0 && !map.ContainsKey(key)) map[key] = (btn, lbl, id);
            else if (btn != null) spares.Add((btn, lbl, id));
        }
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            if (!map.TryGetValue(items[i], out var row))
            {
                if (spares.Count > 0) { row = spares[0]; spares.RemoveAt(0); row.btn.gameObject.name = items[i].name; }
                else if (templateBtn != null)
                {
                    GameObject go = Object.Instantiate(templateBtn.gameObject, templateBtn.transform.parent);
                    go.name = items[i].name;
                    row = (go.GetComponent<Button>(), go.GetComponentInChildren<TMP_Text>(true),
                        !string.IsNullOrEmpty(idSubPath) ? go.transform.Find(idSubPath)?.GetComponent<Image>() : go.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.gameObject != go));
                }
            }
            SerializedProperty el = list.GetArrayElementAtIndex(i);
            bind(el, items[i]);
            el.FindPropertyRelative("button").objectReferenceValue = row.btn;
            el.FindPropertyRelative("label").objectReferenceValue = row.lbl;
            el.FindPropertyRelative("identity").objectReferenceValue = row.id;
        }
        foreach (var s in spares) if (s.btn != null && (items.Length > 0 || s.btn != templateBtn)) Object.DestroyImmediate(s.btn.gameObject);
    }

    public static T FindInScene<T>() where T : Component => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    private static void Assign(Object t, Action<SerializedObject> edit) { if (t == null) return; var o = new SerializedObject(t); edit(o); o.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(t); }
    private static void SetArray<T>(SerializedObject o, string name, T[] v) where T : Object { SerializedProperty p = o.FindProperty(name); if (p == null) return; p.arraySize = v.Length; for (int i = 0; i < v.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = v[i]; }
    private static void ClearRef(SerializedProperty p, Object target) { if (p != null && p.objectReferenceValue == target) p.objectReferenceValue = null; }
    private static void RemoveArrayRef(SerializedProperty p, Object target) { if (p != null && p.isArray) for (int i = p.arraySize - 1; i >= 0; i--) if (p.GetArrayElementAtIndex(i).objectReferenceValue == target) p.DeleteArrayElementAtIndex(i); }
}
