using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace nur_ieren.HidMenu
{
    public class HidMenuWindow : EditorWindow
    {
        SortedDictionary<string, List<string>> _groups;
        readonly Dictionary<string, bool> _foldouts = new Dictionary<string, bool>();
        string _search = "";
        Vector2 _scroll;

        [MenuItem("nur_ieren/HidMenu", false, 1071)]
        static void Open()
        {
            var w = GetWindow<HidMenuWindow>("HidMenu");
            w.minSize = new Vector2(380, 420);
            w.Show();
        }

        void OnEnable()
        {
            Refresh();
        }

        void Refresh()
        {
            try
            {
                _groups = HidMenuCore.CollectGrouped();
            }
            catch (Exception e)
            {
                // 失敗しても _groups を null のままにせず、OnGUI で例外にならないようにする
                Debug.LogWarning("[HidMenu] メニュー一覧の取得に失敗: " + e.Message);
                _groups = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            }
        }

        // 「適用」と「全て表示」で共通の保存・再適用・再読込の経路
        void ApplySettings()
        {
            var s = HidMenuSettings.instance;
            s.SaveSettings();
            bool reload = HidMenuCore.NeedsReload();
            HidMenuCore.ApplyHidden();
            if (reload) EditorUtility.RequestScriptReload();
        }

        void OnGUI()
        {
            var s = HidMenuSettings.instance;
            // 設定アセットが破損・手編集されてリストが null でも描画で落ちないようにする
            if (s.hiddenPaths == null) s.hiddenPaths = new List<string>();
            if (s.hiddenGroups == null) s.hiddenGroups = new List<string>();
            if (_groups == null) Refresh();

            if (!HidMenuCore.IsRemoveApiAvailable)
            {
                EditorGUILayout.HelpBox(
                    "このUnityバージョンでは Menu.RemoveMenuItem が見つからず、メニューを隠せません。",
                    MessageType.Error);
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                _search = GUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("再読込", EditorStyles.toolbarButton, GUILayout.Width(50)))
                    Refresh();
                if (GUILayout.Button("全て表示", EditorStyles.toolbarButton, GUILayout.Width(60)))
                {
                    // チェックを全て外すだけでなく、保存・再表示の反映までその場で行う
                    s.hiddenPaths.Clear();
                    s.hiddenGroups.Clear();
                    ApplySettings();
                }
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var kv in _groups)
            {
                var items = kv.Value
                    .Where(p => string.IsNullOrEmpty(_search) ||
                                p.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
                if (items.Count == 0) continue;

                bool groupHidden = s.hiddenGroups.Contains(kv.Key);
                bool open;
                if (!_foldouts.TryGetValue(kv.Key, out open)) open = false;

                using (new EditorGUILayout.HorizontalScope())
                {
                    open = EditorGUILayout.Foldout(open || !string.IsNullOrEmpty(_search),
                        string.Format("{0}  ({1})", kv.Key, items.Count), true);
                    bool visible = EditorGUILayout.ToggleLeft("表示", !groupHidden, GUILayout.Width(60));
                    if (visible == groupHidden)
                    {
                        if (visible) s.hiddenGroups.Remove(kv.Key);
                        else s.hiddenGroups.Add(kv.Key);
                    }
                }
                _foldouts[kv.Key] = open;

                if (!open && string.IsNullOrEmpty(_search)) continue;

                using (new EditorGUI.DisabledScope(groupHidden))
                {
                    foreach (var path in items)
                    {
                        bool hidden = s.hiddenPaths.Contains(path);
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Space(24);
                            bool visible = EditorGUILayout.ToggleLeft(
                                path.Substring(kv.Key.Length + 1), !hidden);
                            if (visible == hidden)
                            {
                                if (visible) s.hiddenPaths.Remove(path);
                                else s.hiddenPaths.Add(path);
                            }
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.HelpBox(
                "チェックを外したメニューが非表示になります。\n" +
                "表示に戻す場合のみ、メニュー再構築のためスクリプトが再読込されます。\n" +
                "「全て表示」は、保存と再表示の反映までその場で行われます。",
                MessageType.Info);

            using (new EditorGUI.DisabledScope(!HidMenuCore.IsRemoveApiAvailable))
            if (GUILayout.Button("適用", GUILayout.Height(28)))
            {
                ApplySettings();
            }
        }
    }
}
