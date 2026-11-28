using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class MaterialBatchReplacer : EditorWindow
{
    GameObject targetObject;
    Vector2 hierarchyScroll;

    Dictionary<Material, Material> replaceMap = new();
    Dictionary<Material, Color> materialColors = new();

    List<Material> materialList = new();

    const float ROW_HEIGHT = 20f;

    [MenuItem("Tools/Mitsuki/Material Batch Replacer")]
    static void Open()
    {
        GetWindow<MaterialBatchReplacer>("Material Replacer");
    }

    void OnGUI()
    {
        targetObject = (GameObject)EditorGUILayout.ObjectField(
            "対象GameObject", targetObject, typeof(GameObject), true);

        if (targetObject == null) return;

        CollectMaterials(targetObject);
        AssignColors();

        EditorGUILayout.Space(6);

        // ===== 使用マテリアル一覧 =====
        EditorGUILayout.LabelField("使用マテリアル一覧", EditorStyles.boldLabel);

        foreach (var mat in materialList)
        {
            Rect row = EditorGUILayout.BeginHorizontal(GUILayout.Height(ROW_HEIGHT));

            DrawColorRect(materialColors[mat]);

            EditorGUILayout.ObjectField(mat, typeof(Material), false);

            replaceMap[mat] = (Material)EditorGUILayout.ObjectField(
                replaceMap.ContainsKey(mat) ? replaceMap[mat] : null,
                typeof(Material), false);

            EditorGUILayout.EndHorizontal();

            // 行クリック検出
            if (Event.current.type == EventType.MouseDown &&
                row.Contains(Event.current.mousePosition))
            {
                SelectObjectsUsingMaterial(mat);
                Event.current.Use();
            }
        }

        EditorGUILayout.Space(8);

        // ===== ヒエラルキー =====
        EditorGUILayout.LabelField("ヒエラルキー構造（クリックで選択）", EditorStyles.boldLabel);

        hierarchyScroll = EditorGUILayout.BeginScrollView(
            hierarchyScroll,
            GUILayout.ExpandHeight(true)
        );

        DrawHierarchyFiltered(targetObject.transform, 0);

        EditorGUILayout.EndScrollView();

        // ===== 下部固定ボタン =====
        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("マテリアルを一括置換", GUILayout.Height(28)))
        {
            ReplaceMaterials(targetObject);
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(4);
    }

    // ================= Material =================

    void CollectMaterials(GameObject root)
    {
        materialList.Clear();
        var set = new HashSet<Material>();

        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m != null && set.Add(m))
                    materialList.Add(m);
            }
        }
    }

    void AssignColors()
    {
        materialColors.Clear();

        int count = materialList.Count;
        for (int i = 0; i < count; i++)
        {
            float h = (float)i / count;
            materialColors[materialList[i]] = Color.HSVToRGB(h, 0.65f, 1f);
        }
    }

    void SelectObjectsUsingMaterial(Material mat)
    {
        var selected = new List<GameObject>();

        foreach (var r in targetObject.GetComponentsInChildren<Renderer>(true))
        {
            if (r.sharedMaterials.Contains(mat))
                selected.Add(r.gameObject);
        }

        Selection.objects = selected.ToArray();
        if (selected.Count > 0)
            EditorGUIUtility.PingObject(selected[0]);
    }

    // ================= Hierarchy =================

    void DrawHierarchyFiltered(Transform t, int indent)
    {
        if (!HasMaterialInChildren(t)) return;

        Rect row = EditorGUILayout.BeginHorizontal();
        GUILayout.Space(indent * 14);

        var colors = GetUsedMaterialColors(t);
        if (colors.Count > 0)
            DrawColoredLabel(t.name, BlendColors(colors));
        else
            EditorGUILayout.LabelField(t.name);

        EditorGUILayout.EndHorizontal();

        // 行クリック → Scene選択
        if (Event.current.type == EventType.MouseDown &&
            row.Contains(Event.current.mousePosition))
        {
            Selection.activeGameObject = t.gameObject;
            EditorGUIUtility.PingObject(t.gameObject);
            Event.current.Use();
        }

        foreach (Transform child in t)
            DrawHierarchyFiltered(child, indent + 1);
    }

    bool HasMaterialInChildren(Transform t)
    {
        if (HasMaterial(t)) return true;
        foreach (Transform c in t)
            if (HasMaterialInChildren(c)) return true;
        return false;
    }

    bool HasMaterial(Transform t)
    {
        var r = t.GetComponent<Renderer>();
        return r != null && r.sharedMaterials.Length > 0;
    }

    List<Color> GetUsedMaterialColors(Transform t)
    {
        var list = new List<Color>();
        var r = t.GetComponent<Renderer>();
        if (r == null) return list;

        foreach (var m in r.sharedMaterials)
            if (m != null && materialColors.ContainsKey(m))
                list.Add(materialColors[m]);

        return list;
    }

    // ================= Drawing =================

    void DrawColorRect(Color c)
    {
        Rect r = GUILayoutUtility.GetRect(16, 16, GUILayout.Width(18));
        EditorGUI.DrawRect(r, c);
    }

    void DrawColoredLabel(string text, Color bg)
    {
        Rect rect = GUILayoutUtility.GetRect(200, 18);
        EditorGUI.DrawRect(rect, bg);

        var style = new GUIStyle(EditorStyles.label)
        {
            normal = { textColor = Color.black },
            padding = new RectOffset(4, 0, 0, 0),
            alignment = TextAnchor.MiddleLeft
        };

        EditorGUI.LabelField(rect, text, style);
    }

    Color BlendColors(List<Color> colors)
    {
        Color c = Color.black;
        foreach (var col in colors) c += col;
        return c / colors.Count;
    }

    // ================= Replace =================

    void ReplaceMaterials(GameObject root)
    {
        Undo.RegisterFullObjectHierarchyUndo(root, "Replace Materials");

        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null &&
                    replaceMap.ContainsKey(mats[i]) &&
                    replaceMap[mats[i]] != null)
                {
                    mats[i] = replaceMap[mats[i]];
                }
            }
            r.sharedMaterials = mats;
        }
    }
}
