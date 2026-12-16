using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Editor unificado de Bouncy Bally para ajustar parametros, crear assets (Bolas, Skills, Pines, Efectos, Logros, Gachas, Recompensas) y editar el Skill Tree.</summary>
public class GaltonEditorWindow : EditorWindow
{
    private enum Tab { Settings, Balls, Skills, Tree, Pins, Effects, Goals, Gachas, Rewards }
    private static readonly string[] Tabs = { "Settings", "Balls", "Skills", "Tree", "Pins", "Effects", "Goals", "Gachas", "Rewards" };

    private Tab tab;
    private string search = "";
    private int branchFilter;
    private Object selected;
    private Editor cachedEditor;
    private Vector2 listScroll, inspectorScroll, treePan = new Vector2(80, 60);
    private float treeZoom = 1f;
    private bool snapGrid = true, pickingPrereq, panning;
    private SkillDefinition draggingNode;
    private BouncyBallySettings settings;
    private BallDefinition[] balls = Array.Empty<BallDefinition>();
    private SkillDefinition[] skills = Array.Empty<SkillDefinition>();
    private PinModifierDefinition[] pins = Array.Empty<PinModifierDefinition>();
    private BatchEffectDefinition[] effects = Array.Empty<BatchEffectDefinition>();
    private ChallengeDefinition[] goals = Array.Empty<ChallengeDefinition>();
    private GachaDefinition[] gachas = Array.Empty<GachaDefinition>();
    private RewardDefinition[] rewards = Array.Empty<RewardDefinition>();

    [MenuItem("Tools/Bouncy Bally/Editor")]
    public static void Open() => GetWindow<GaltonEditorWindow>("Bouncy Bally Editor").minSize = new Vector2(880, 560);

    private void OnEnable() => Refresh();
    private void OnProjectChange() => Refresh();
    private void OnDisable() { if (cachedEditor != null) DestroyImmediate(cachedEditor); }

    private void Refresh()
    {
        settings = GaltonSceneBuilder.LoadOrCreateSettings();
        balls = GaltonSceneBuilder.Load<BallDefinition>();
        skills = GaltonSceneBuilder.Load<SkillDefinition>();
        pins = GaltonSceneBuilder.Load<PinModifierDefinition>();
        effects = GaltonSceneBuilder.Load<BatchEffectDefinition>();
        goals = GaltonSceneBuilder.Load<ChallengeDefinition>();
        gachas = GaltonSceneBuilder.Load<GachaDefinition>();
        rewards = GaltonSceneBuilder.Load<RewardDefinition>();
        Repaint();
    }

    private void OnGUI()
    {
        if (settings == null) Refresh();
        DrawToolbar();
        if (tab == Tab.Settings) DrawInspectorPanel(settings);
        else if (tab == Tab.Tree) DrawTreeTab();
        else DrawSplitAssetTab();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        int next = GUILayout.Toolbar((int)tab, Tabs, EditorStyles.toolbarButton);
        if (next != (int)tab) { tab = (Tab)next; pickingPrereq = false; Object[] list = CurrentCatalog(); if (list.Length > 0 && Array.IndexOf(list, selected) < 0) selected = list[0]; }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Fix IDs", EditorStyles.toolbarButton, GUILayout.Width(58))) { GaltonSceneBuilder.RepairIds(); Refresh(); }
        if (GUILayout.Button("Sync All", EditorStyles.toolbarButton, GUILayout.Width(68))) { GaltonSceneBuilder.Sync(); Refresh(); }
        if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(48))) AssetDatabase.SaveAssets();
        EditorGUILayout.EndHorizontal();
    }

    private Object[] CurrentCatalog() => tab switch
    {
        Tab.Balls => balls, Tab.Skills or Tab.Tree => skills, Tab.Pins => pins, Tab.Effects => effects,
        Tab.Goals => goals, Tab.Gachas => gachas, Tab.Rewards => rewards, _ => Array.Empty<Object>()
    };

    private string CurrentFolder() => tab switch
    {
        Tab.Balls => "Assets/Balls", Tab.Skills or Tab.Tree => "Assets/Skills", Tab.Pins => "Assets/Modifiers",
        Tab.Effects => "Assets/Effects", Tab.Goals => "Assets/Goals", Tab.Gachas => "Assets/Gacha", Tab.Rewards => "Assets/Rewards", _ => "Assets"
    };

    private void DrawSplitAssetTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(275));
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        search = GUILayout.TextField(search, EditorStyles.toolbarSearchField);
        if (GUILayout.Button("x", EditorStyles.toolbarButton, GUILayout.Width(20))) search = "";
        EditorGUILayout.EndHorizontal();
        if (tab == Tab.Skills) DrawBranchPopup();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Create")) CreateCurrentAsset();
        GUI.enabled = selected != null;
        if (GUILayout.Button("Duplicate", GUILayout.Width(72))) DuplicateSelected();
        if (GUILayout.Button("Delete", GUILayout.Width(56)) && EditorUtility.DisplayDialog("Delete Asset", $"Delete '{selected.name}' and clean all references?", "Delete", "Cancel"))
        { GaltonSceneBuilder.DeleteAsset(selected); selected = null; Refresh(); }
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        foreach (Object item in CurrentCatalog())
        {
            if (!MatchesFilter(item)) continue;
            Rect r = EditorGUILayout.BeginHorizontal(item == selected ? EditorStyles.selectionRect : EditorStyles.helpBox);
            EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 3, 5, r.height - 6), AccentOf(item));
            GUILayout.Space(8);
            if (GUILayout.Button($"{LabelOf(item)}\n<size=10><color=#9aa4b2>{SubtitleOf(item)}</color></size>", RichLabelStyle(), GUILayout.ExpandWidth(true))) selected = item;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        EditorGUILayout.BeginVertical();
        DrawInspectorPanel(selected);
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawBranchPopup()
    {
        string[] names = new string[balls.Length + 2];
        names[0] = "All Branches"; names[1] = "Core";
        for (int i = 0; i < balls.Length; i++) names[i + 2] = balls[i].Title;
        branchFilter = EditorGUILayout.Popup("Branch", Mathf.Clamp(branchFilter, 0, names.Length - 1), names);
    }

    private bool MatchesFilter(Object item)
    {
        if (item == null) return false;
        if (item is SkillDefinition sk && branchFilter > 0)
        {
            if (branchFilter == 1 && sk.SectionBall != null) return false;
            if (branchFilter >= 2 && branchFilter - 2 < balls.Length && sk.SectionBall != balls[branchFilter - 2]) return false;
        }
        return string.IsNullOrWhiteSpace(search) || LabelOf(item).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 || item.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void DrawInspectorPanel(Object target)
    {
        if (target == null) { EditorGUILayout.HelpBox("Select or create an asset from the left panel.", MessageType.Info); return; }
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        EditorGUILayout.LabelField(LabelOf(target), EditorStyles.boldLabel);
        if (target is SkillDefinition sk)
        {
            if (GUILayout.Button("+ Child Skill", GUILayout.Width(92))) CreateSkill(sk, sk.Position + new Vector2(0f, 0.08f));
            if (GUILayout.Button("Open in Tree", GUILayout.Width(92))) { tab = Tab.Tree; selected = sk; FocusNode(sk); }
        }
        else if (target is GachaDefinition gacha && GUILayout.Button("+ New Reward", GUILayout.Width(96))) CreateRewardForGacha(gacha);
        if (GUILayout.Button("Ping", GUILayout.Width(48))) EditorGUIUtility.PingObject(target);
        EditorGUILayout.EndHorizontal();

        inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
        Editor.CreateCachedEditor(target, null, ref cachedEditor);
        cachedEditor?.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }

    private void CreateCurrentAsset()
    {
        if (tab == Tab.Balls) CreateBall();
        else if (tab == Tab.Skills) CreateSkill(null, new Vector2(0.5f, 0.5f));
        else selected = tab switch
        {
            Tab.Pins => CreateAsset<PinModifierDefinition>("New Pin Modifier", m => { m.id = NewId(); m.title = m.name; }),
            Tab.Effects => CreateAsset<BatchEffectDefinition>("New Batch Effect", e => { e.id = NewId(); e.title = e.name; }),
            Tab.Goals => CreateAsset<ChallengeDefinition>("New Goal", c => { c.id = NewId(); c.title = c.name; }),
            Tab.Gachas => CreateAsset<GachaDefinition>("New Gacha", g => { g.id = NewId(); g.title = g.name; }),
            Tab.Rewards => CreateAsset<RewardDefinition>("New Reward", r => { r.id = NewId(); r.title = r.name; }),
            _ => selected
        };
        GaltonSceneBuilder.Sync();
        Refresh();
    }

    private void CreateBall()
    {
        selected = CreateAsset<BallDefinition>("New Ball", b =>
        {
            BallController basePrefab = AssetDatabase.LoadAssetAtPath<BallController>("Assets/Prefab/Basic.prefab") ?? balls.Select(x => x.Prefab).FirstOrDefault(p => p != null);
            BallController cloned = null;
            if (basePrefab != null)
            {
                string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"Assets/Prefab/{b.name}.prefab");
                if (AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(basePrefab), prefabPath)) cloned = AssetDatabase.LoadAssetAtPath<BallController>(prefabPath);
            }
            var so = new SerializedObject(b);
            so.FindProperty("title").stringValue = b.name;
            so.FindProperty("symbol").stringValue = b.name.Substring(0, 1).ToUpperInvariant();
            if (cloned != null) so.FindProperty("prefab").objectReferenceValue = cloned;
            so.ApplyModifiedPropertiesWithoutUndo();
        });
    }

    private void CreateSkill(SkillDefinition parent, Vector2 pos)
    {
        selected = CreateAsset<SkillDefinition>(parent != null ? $"{parent.Title} Upgrade" : "New Skill", s =>
        {
            var so = new SerializedObject(s);
            so.FindProperty("title").stringValue = s.name;
            so.FindProperty("prerequisite").objectReferenceValue = parent;
            so.FindProperty("position").vector2Value = ClampNorm(pos);
            if (parent != null)
            {
                so.FindProperty("firstCost").floatValue = Mathf.Round((float)parent.CostAt(0) * 2.5f);
                if (parent.SectionBall != null) { SerializedProperty tb = so.FindProperty("targetBalls"); tb.arraySize = 1; tb.GetArrayElementAtIndex(0).objectReferenceValue = parent.SectionBall; }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        });
        GaltonSceneBuilder.Sync();
        Refresh();
    }

    private void CreateRewardForGacha(GachaDefinition gacha)
    {
        RewardDefinition reward = CreateAsset<RewardDefinition>($"{gacha.title} Reward", r => { r.id = NewId(); r.title = r.name; });
        Undo.RecordObject(gacha, "Add Reward");
        gacha.rewards = (gacha.rewards ?? Array.Empty<RewardDefinition>()).Append(reward).ToArray();
        EditorUtility.SetDirty(gacha);
        GaltonSceneBuilder.Sync();
        Refresh();
    }

    private void DuplicateSelected()
    {
        string src = AssetDatabase.GetAssetPath(selected);
        if (string.IsNullOrEmpty(src)) return;
        string dst = AssetDatabase.GenerateUniqueAssetPath(src);
        if (!AssetDatabase.CopyAsset(src, dst)) return;
        Object copy = AssetDatabase.LoadAssetAtPath<Object>(dst);
        if (copy is PinModifierDefinition p) p.id = NewId();
        else if (copy is ChallengeDefinition c) c.id = NewId();
        else if (copy is GachaDefinition g) g.id = NewId();
        else if (copy is RewardDefinition r) r.id = NewId();
        else if (copy is BatchEffectDefinition e) e.id = NewId();
        if (copy != null) EditorUtility.SetDirty(copy);
        selected = copy; GaltonSceneBuilder.Sync(); Refresh();
    }

    private T CreateAsset<T>(string baseName, Action<T> setup) where T : ScriptableObject
    {
        string folder = CurrentFolder();
        Directory.CreateDirectory(folder);
        string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{baseName}.asset");
        T asset = CreateInstance<T>();
        asset.name = Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(asset, path);
        setup?.Invoke(asset);
        EditorUtility.SetDirty(asset); AssetDatabase.SaveAssets();
        return asset;
    }

    private void DrawTreeTab()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        DrawBranchPopup();
        search = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.Width(130));
        treeZoom = GUILayout.HorizontalSlider(treeZoom, 0.35f, 2.2f, GUILayout.Width(85));
        if (GUILayout.Button("Fit", EditorStyles.toolbarButton, GUILayout.Width(34))) { treeZoom = 1f; treePan = new Vector2(30, 30); }
        if (GUILayout.Button("Focus", EditorStyles.toolbarButton, GUILayout.Width(46)) && selected is SkillDefinition fs) FocusNode(fs);
        snapGrid = GUILayout.Toggle(snapGrid, "Snap 2.5%", EditorStyles.toolbarButton, GUILayout.Width(68));
        if (GUILayout.Button("+ Root", EditorStyles.toolbarButton, GUILayout.Width(52))) CreateSkill(null, new Vector2(0.5f, 0.25f));
        GUI.enabled = selected is SkillDefinition;
        if (GUILayout.Button("+ Child", EditorStyles.toolbarButton, GUILayout.Width(52)) && selected is SkillDefinition ps) CreateSkill(ps, ps.Position + new Vector2(0f, 0.08f));
        if (GUILayout.Button(pickingPrereq ? "Cancel Pick" : "Pick Prereq", EditorStyles.toolbarButton, GUILayout.Width(80))) pickingPrereq = !pickingPrereq;
        if (GUILayout.Button("Clear Prereq", EditorStyles.toolbarButton, GUILayout.Width(80)) && selected is SkillDefinition cs) SetPrerequisite(cs, null);
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        Rect canvas = GUILayoutUtility.GetRect(10, 10000, 10, 10000, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        EditorGUI.DrawRect(canvas, new Color(0.08f, 0.1f, 0.14f));
        GUI.BeginClip(canvas);
        Vector2 worldSize = new Vector2(1800, 1000) * treeZoom;
        DrawTreeGrid(worldSize);
        DrawTreeEdges(worldSize);
        HandleTreeEvents(new Rect(0, 0, canvas.width, canvas.height), worldSize);
        DrawTreeNodes(worldSize);
        GUI.EndClip();

        if (selected is SkillDefinition selSkill) DrawSelectedSkillBar(selSkill);
    }

    private Vector2 ToCanvas(Vector2 norm, Vector2 worldSize) => treePan + new Vector2(norm.x * worldSize.x, (1f - norm.y) * worldSize.y);
    private Vector2 ToNorm(Vector2 pos, Vector2 worldSize) => ClampNorm(new Vector2((pos.x - treePan.x) / Mathf.Max(1f, worldSize.x), 1f - (pos.y - treePan.y) / Mathf.Max(1f, worldSize.y)));
    private static Vector2 ClampNorm(Vector2 p) => new Vector2(Mathf.Clamp(p.x, 0.02f, 0.98f), Mathf.Clamp(p.y, 0.02f, 0.98f));
    private void FocusNode(SkillDefinition s) { Vector2 ws = new Vector2(1800, 1000) * treeZoom; treePan = new Vector2(position.width * 0.45f - s.Position.x * ws.x, position.height * 0.35f - (1f - s.Position.y) * ws.y); }

    private void DrawTreeGrid(Vector2 worldSize)
    {
        Handles.BeginGUI(); Handles.color = new Color(1f, 1f, 1f, 0.06f);
        for (int i = 0; i <= 10; i++) { float t = i * 0.1f; Handles.DrawLine(ToCanvas(new Vector2(t, 0), worldSize), ToCanvas(new Vector2(t, 1), worldSize)); Handles.DrawLine(ToCanvas(new Vector2(0, t), worldSize), ToCanvas(new Vector2(1, t), worldSize)); }
        Handles.EndGUI();
    }

    private void DrawTreeEdges(Vector2 worldSize)
    {
        Handles.BeginGUI();
        foreach (SkillDefinition s in skills)
        {
            if (s.Prerequisite == null || !MatchesFilter(s)) continue;
            bool hi = s == selected || s.Prerequisite == selected;
            Handles.color = hi ? GaltonTheme.Gold : new Color(0.55f, 0.7f, 0.9f, 0.55f);
            Handles.DrawAAPolyLine(hi ? 3.5f : 2f, ToCanvas(s.Prerequisite.Position, worldSize), ToCanvas(s.Position, worldSize));
        }
        Handles.EndGUI();
    }

    private void DrawTreeNodes(Vector2 worldSize)
    {
        float w = Mathf.Clamp(116f * treeZoom, 64f, 170f), h = Mathf.Clamp(52f * treeZoom, 32f, 76f);
        foreach (SkillDefinition s in skills)
        {
            if (!MatchesFilter(s)) continue;
            Vector2 c = ToCanvas(s.Position, worldSize);
            Rect r = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            EditorGUI.DrawRect(r, s == selected ? new Color(0.95f, 0.76f, 0.25f) : new Color(0.16f, 0.2f, 0.27f));
            EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.11f, 0.14f, 0.19f));
            EditorGUI.DrawRect(new Rect(r.x + 2, r.y + 2, 5, r.height - 4), AccentOf(s));
            GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 14, r.height - 8), $"<b>{s.Title}</b>\n<size=10>{GaltonNumbers.Format(s.CostAt(0))} · Lv{s.MaxLevel}</size>", RichLabelStyle());
        }
    }

    private void HandleTreeEvents(Rect canvas, Vector2 worldSize)
    {
        Event e = Event.current;
        if (!canvas.Contains(e.mousePosition) && draggingNode == null && !panning) return;
        float w = Mathf.Clamp(116f * treeZoom, 64f, 170f), h = Mathf.Clamp(52f * treeZoom, 32f, 76f);
        if (e.type == EventType.ScrollWheel) { float old = treeZoom; treeZoom = Mathf.Clamp(treeZoom - e.delta.y * 0.04f, 0.35f, 2.2f); treePan = e.mousePosition - (e.mousePosition - treePan) * (treeZoom / old); e.Use(); Repaint(); }
        else if (e.type == EventType.MouseDown)
        {
            SkillDefinition hit = skills.LastOrDefault(s => MatchesFilter(s) && new Rect(ToCanvas(s.Position, worldSize) - new Vector2(w * 0.5f, h * 0.5f), new Vector2(w, h)).Contains(e.mousePosition));
            if (e.button == 0 && hit != null) { if (pickingPrereq && selected is SkillDefinition ch && ch != hit) { SetPrerequisite(ch, hit); pickingPrereq = false; } else { selected = hit; draggingNode = hit; } e.Use(); Repaint(); }
            else if (e.button == 2 || (e.button == 0 && hit == null)) { panning = true; e.Use(); }
        }
        else if (e.type == EventType.MouseDrag)
        {
            if (draggingNode != null)
            {
                Vector2 n = ToNorm(e.mousePosition, worldSize);
                if (snapGrid) n = new Vector2(Mathf.Round(n.x / 0.025f) * 0.025f, Mathf.Round(n.y / 0.025f) * 0.025f);
                Undo.RecordObject(draggingNode, "Move Skill Node");
                var so = new SerializedObject(draggingNode); so.FindProperty("position").vector2Value = ClampNorm(n); so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(draggingNode); e.Use(); Repaint();
            }
            else if (panning) { treePan += e.delta; e.Use(); Repaint(); }
        }
        else if (e.type == EventType.MouseUp)
        {
            if (draggingNode != null)
            {
                SkillTreeController tc = GaltonSceneBuilder.FindInScene<SkillTreeController>();
                SkillNodeUI sn = tc != null ? tc.GetComponentsInChildren<SkillNodeUI>(true).FirstOrDefault(n => n.Skill == draggingNode) : null;
                if (sn != null) GaltonSceneBuilder.SyncNodeRect(sn, draggingNode, settings);
                draggingNode = null; e.Use();
            }
            panning = false;
        }
    }

    private void SetPrerequisite(SkillDefinition child, SkillDefinition parent)
    {
        for (SkillDefinition p = parent; p != null; p = p.Prerequisite) if (p == child) { EditorUtility.DisplayDialog("Cycle Detected", "Cannot assign a prerequisite that creates a loop.", "OK"); return; }
        Undo.RecordObject(child, "Set Prerequisite");
        var so = new SerializedObject(child); so.FindProperty("prerequisite").objectReferenceValue = parent; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(child);
    }

    private void DrawSelectedSkillBar(SkillDefinition s)
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
        var so = new SerializedObject(s);
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(so.FindProperty("title"), GUIContent.none, GUILayout.Width(160));
        EditorGUILayout.PropertyField(so.FindProperty("firstCost"), new GUIContent("Cost"), GUILayout.Width(130));
        EditorGUILayout.PropertyField(so.FindProperty("costGrowth"), new GUIContent("Growth"), GUILayout.Width(115));
        EditorGUILayout.PropertyField(so.FindProperty("maxLevel"), new GUIContent("Lv"), GUILayout.Width(95));
        EditorGUILayout.PropertyField(so.FindProperty("prerequisite"), GUIContent.none, GUILayout.Width(140));
        if (EditorGUI.EndChangeCheck()) { so.ApplyModifiedProperties(); EditorUtility.SetDirty(s); }
        if (GUILayout.Button("Inspect", GUILayout.Width(64))) tab = Tab.Skills;
        EditorGUILayout.EndHorizontal();
    }

    private string LabelOf(Object o) => o switch { BallDefinition b => b.Title, SkillDefinition s => s.Title, PinModifierDefinition p => p.title, BatchEffectDefinition e => e.title, ChallengeDefinition c => c.title, GachaDefinition g => g.title, RewardDefinition r => r.title, _ => o.name };
    private string SubtitleOf(Object o) => o switch { BallDefinition b => b.RandomOnly ? "Random Only" : b.name, SkillDefinition s => $"{s.Effect} · {GaltonNumbers.Format(s.CostAt(0))}", PinModifierDefinition p => $"{p.effect} · {p.symbol}", BatchEffectDefinition e => $"{e.effectType}", ChallengeDefinition c => $"{c.metric}", GachaDefinition g => $"{(g.rewards != null ? g.rewards.Length : 0)} rewards", RewardDefinition r => $"{r.effect}", _ => o.GetType().Name };
    private Color AccentOf(Object o) => o switch { BallDefinition b => b.DisplayColor, SkillDefinition s => GaltonTheme.BranchColor(s, GaltonTheme.Emerald), PinModifierDefinition p => p.color, BatchEffectDefinition e => e.color, GachaDefinition g => g.color, _ => GaltonTheme.Emerald };
    private static GUIStyle RichLabelStyle() => new GUIStyle(EditorStyles.label) { richText = true, wordWrap = false };
    private static string NewId() => GUID.Generate().ToString().Substring(0, 8);
}

/// <summary>Inspector personalizado de BallDefinition que muestra inline el ScriptableObject de comportamiento.</summary>
[CustomEditor(typeof(BallDefinition))]
public class BallDefinitionInspector : Editor
{
    private Editor behaviorEditor;
    private void OnDisable() { if (behaviorEditor != null) DestroyImmediate(behaviorEditor); }
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        SerializedProperty prop = serializedObject.FindProperty("customBehavior");
        if (prop.objectReferenceValue != null)
        {
            EditorGUILayout.Space(6); EditorGUILayout.LabelField("Ball Behaviour Details", EditorStyles.boldLabel);
            CreateCachedEditor(prop.objectReferenceValue, null, ref behaviorEditor); behaviorEditor?.OnInspectorGUI();
        }
        else if (GUILayout.Button("Create Custom Behaviour Asset"))
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Path.GetDirectoryName(AssetDatabase.GetAssetPath(target))}/{target.name}_Behaviour.asset");
            BallBehaviour bh = CreateInstance<BallBehaviour>(); AssetDatabase.CreateAsset(bh, path);
            serializedObject.Update(); prop.objectReferenceValue = bh; serializedObject.ApplyModifiedProperties(); AssetDatabase.SaveAssets();
        }
    }
}
