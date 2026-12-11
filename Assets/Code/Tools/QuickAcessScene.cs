#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using UnityConsole;

[InitializeOnLoad]
public static class QuickSceneSwitcher
{
    private static readonly List<EditorBuildSettingsScene> _scenes = new();
    private static Vector2 _scrollPos;
    private static GUIStyle _nameStyle;
    private static GUIStyle _activeNameStyle;

    private const int MaxVisible = 5;
    private const float RowWidth = 160f;
    private const float RowHeight = 24f;
    private const float ScrollbarWidth = 15f;
    private const float Padding = 12f;
    private const float BottomOffset = 34f;

    private static readonly Color RowColor = new Color(0.22f, 0.22f, 0.22f, 0.95f);
    private static readonly Color HoverColor = new Color(0.30f, 0.30f, 0.30f, 0.98f);
    private static readonly Color ActiveColor = new Color(0.36f, 0.36f, 0.36f, 0.98f);
    private static readonly Color DividerColor = new Color(0f, 0f, 0f, 0.25f);
    private static readonly Color TrackColor = new Color(0.16f, 0.16f, 0.16f, 1f);

    static QuickSceneSwitcher()
    {
        EditorBuildSettings.sceneListChanged += RefreshSceneList;
        SceneView.duringSceneGui += OnSceneGUI;

        RefreshSceneList();
    }

    [MenuItem("Tools/Quick Scene Switcher/Refresh Scenes")]
    private static void RefreshScenesMenu()
    {
        RefreshSceneList();

        foreach (SceneView sceneView in SceneView.sceneViews)
            sceneView.Repaint();

        Logger.Debug(true,
            category: nameof(QuickSceneSwitcher),
            message: $"Scene list refreshed. {_scenes.Count} enabled scenes found."
        );
    }

    private static void RefreshSceneList()
    {
        _scenes.Clear();

        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
                _scenes.Add(scene);
        }
    }

    private static void EnsureStyles()
    {
        if (_nameStyle != null)
            return;

        _nameStyle = new GUIStyle(EditorStyles.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            normal = { textColor = new Color(0.85f, 0.85f, 0.85f) }
        };

        _activeNameStyle = new GUIStyle(_nameStyle)
        {
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
    }

    private static void DrawRow(Rect rect, string sceneName, bool isActive, bool disabled)
    {
        bool hover = !isActive && !disabled && rect.Contains(Event.current.mousePosition);

        Color previousColor = GUI.color;

        GUI.color = new Color(
            1f,
            1f,
            1f,
            disabled && !isActive ? 0.5f : 1f
        );

        EditorGUI.DrawRect(
            rect,
            isActive ? ActiveColor : hover ? HoverColor : RowColor
        );

        EditorGUI.DrawRect(
            new Rect(rect.x, rect.yMax - 1f, rect.width, 1f),
            DividerColor
        );

        Texture icon = EditorGUIUtility.IconContent("SceneAsset Icon").image;

        if (icon != null)
        {
            GUI.DrawTexture(
                new Rect(
                    rect.x + 6f,
                    rect.y + (rect.height - 16f) * 0.5f,
                    16f,
                    16f
                ),
                icon,
                ScaleMode.ScaleToFit
            );
        }

        GUI.Label(
            new Rect(rect.x + 26f, rect.y, rect.width - 32f, rect.height),
            sceneName,
            isActive ? _activeNameStyle : _nameStyle
        );

        GUI.color = previousColor;
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (_scenes.Count == 0)
            return;

        EnsureStyles();

        sceneView.wantsMouseMove = true;

        bool disabled =
            EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isUpdating ||
            EditorApplication.isCompiling;

        bool needsScroll = _scenes.Count > MaxVisible;

        float panelWidth = RowWidth + (needsScroll ? ScrollbarWidth : 0f);
        float panelHeight = Mathf.Min(_scenes.Count, MaxVisible) * RowHeight;

        Rect panelRect = new Rect(
            sceneView.position.width - panelWidth - Padding,
            sceneView.position.height - panelHeight - BottomOffset,
            panelWidth,
            panelHeight
        );

        Event currentEvent = Event.current;

        if (currentEvent.type == EventType.MouseMove &&
            panelRect.Contains(currentEvent.mousePosition))
        {
            sceneView.Repaint();
        }

        string activePath = EditorSceneManager.GetActiveScene().path;

        Handles.BeginGUI();

        GUILayout.BeginArea(panelRect);

        if (needsScroll && currentEvent.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(
                new Rect(RowWidth, 0f, ScrollbarWidth, panelHeight),
                TrackColor
            );
        }

        _scrollPos = GUILayout.BeginScrollView(
            _scrollPos,
            GUIStyle.none,
            GUI.skin.verticalScrollbar
        );

        foreach (EditorBuildSettingsScene scene in _scenes)
        {
            Rect row = GUILayoutUtility.GetRect(
                RowWidth,
                RowHeight,
                GUILayout.Width(RowWidth)
            );

            bool isActive = scene.path == activePath;

            if (currentEvent.type == EventType.Repaint)
            {
                DrawRow(
                    row,
                    Path.GetFileNameWithoutExtension(scene.path),
                    isActive,
                    disabled
                );
            }

            EditorGUI.BeginDisabledGroup(isActive || disabled);

            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(scene.path);
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUI.EndDisabledGroup();
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        Handles.EndGUI();
    }
}

#endif
