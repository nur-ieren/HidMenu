using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace nur_ieren.HidMenu
{
    public static class HidMenuCore
    {
        const string SelfRoot = "nur_ieren";

        static readonly MethodInfo s_remove = typeof(Menu).GetMethod(
            "RemoveMenuItem",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);

        // 最後に適用した状態（ドメインリロードでリセット→起動時に再適用されるので設定と一致する）
        static HashSet<string> s_appliedPaths = new HashSet<string>();
        static HashSet<string> s_appliedGroups = new HashSet<string>();

        // 削除対象パスのキャッシュ（TypeCache走査は重いので ApplyHidden 時のみ作り直す）
        static List<string> s_targets = new List<string>();

        public static bool IsRemoveApiAvailable { get { return s_remove != null; } }

        /// <summary>ショートカット表記( %g #g &g _g )を除いたパス。</summary>
        public static string Normalize(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            return Regex.Replace(path, @"\s[%#&_^]+[^\s/]*$", "").Trim();
        }

        public static string TopLevel(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            int i = path.IndexOf('/');
            return i < 0 ? path : path.Substring(0, i);
        }

        // 設定アセットが破損・手編集されてリストが null や null 要素を含む場合に備える
        static List<string> SafeList(List<string> list)
        {
            return list == null
                ? new List<string>()
                : list.Where(p => !string.IsNullOrEmpty(p)).ToList();
        }

        static bool IsProtected(string path)
        {
            return TopLevel(path) == SelfRoot;
        }

        /// <summary>[MenuItem]で登録されているメニューを最上位ごとにまとめて返す。</summary>
        public static SortedDictionary<string, List<string>> CollectGrouped()
        {
            var set = new SortedSet<string>(StringComparer.Ordinal);
            try
            {
                foreach (var method in TypeCache.GetMethodsWithAttribute<MenuItem>())
                {
                    try
                    {
                        foreach (var obj in method.GetCustomAttributes(typeof(MenuItem), false))
                        {
                            var attr = (MenuItem)obj;
                            if (attr.validate) continue;
                            var raw = attr.menuItem;
                            if (string.IsNullOrEmpty(raw)) continue;
                            if (raw.StartsWith("internal:", StringComparison.Ordinal)) continue;
                            if (raw.StartsWith("CONTEXT/", StringComparison.Ordinal)) continue;
                            var p = Normalize(raw);
                            if (string.IsNullOrEmpty(p) || p.IndexOf('/') < 0) continue;
                            if (IsProtected(p)) continue;
                            set.Add(p);
                        }
                    }
                    catch (Exception e)
                    {
                        // 1つのメソッドの属性取得に失敗しても収集全体は止めない
                        Debug.LogWarning("[HidMenu] メニュー項目の収集に失敗: " + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HidMenu] メニュー項目の収集に失敗: " + e.Message);
            }

            var result = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var p in set)
            {
                var top = TopLevel(p);
                List<string> list;
                if (!result.TryGetValue(top, out list))
                {
                    list = new List<string>();
                    result[top] = list;
                }
                list.Add(p);
            }
            return result;
        }

        /// <summary>設定からスナップショットと削除対象キャッシュを作り直し、メニューを取り除く。</summary>
        public static void ApplyHidden()
        {
            // 起動時適用で例外が出ても、後続の処理(バースト開始等)が止まらないようにする
            try
            {
                var s = HidMenuSettings.instance;
                var hiddenPaths = SafeList(s.hiddenPaths);
                var hiddenGroups = SafeList(s.hiddenGroups);

                var targets = new HashSet<string>(hiddenPaths);
                if (hiddenGroups.Count > 0)
                {
                    foreach (var kv in CollectGrouped())
                    {
                        if (!hiddenGroups.Contains(kv.Key)) continue;
                        foreach (var p in kv.Value) targets.Add(p);
                    }
                }

                s_appliedPaths = new HashSet<string>(hiddenPaths);
                s_appliedGroups = new HashSet<string>(hiddenGroups);
                s_targets = targets.Where(p => !IsProtected(p)).ToList();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HidMenu] 非表示設定の適用に失敗: " + e.Message);
                return;
            }

            Reapply();
        }

        /// <summary>キャッシュ済みの対象を取り除くだけ（軽量）。メニューが再構築された後の取りこぼし対策用。</summary>
        public static void Reapply()
        {
            if (s_remove == null) return;
            for (int i = 0; i < s_targets.Count; i++)
            {
                try { s_remove.Invoke(null, new object[] { s_targets[i] }); }
                catch (Exception) { /* 存在しないパスは無視 */ }
            }
        }

        public static bool HasTargets { get { return s_targets.Count > 0; } }

        /// <summary>「表示に戻した」項目があれば、メニュー再構築のためスクリプトリロードが必要。</summary>
        public static bool NeedsReload()
        {
            try
            {
                var s = HidMenuSettings.instance;
                var hiddenPaths = SafeList(s.hiddenPaths);
                var hiddenGroups = SafeList(s.hiddenGroups);
                if (s_appliedPaths.Any(p => !hiddenPaths.Contains(p))) return true;
                if (s_appliedGroups.Any(g => !hiddenGroups.Contains(g))) return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HidMenu] 再読込要否の判定に失敗: " + e.Message);
            }
            return false;
        }
    }

    [InitializeOnLoad]
    static class HidMenuBootstrap
    {
        const double BurstSeconds = 10.0;  // きっかけ後に再適用を続ける時間
        const double BurstInterval = 1.0;  // 再適用の間隔

        static double s_burstEnd;
        static double s_nextTick;

        static HidMenuBootstrap()
        {
            // 起動・リロード直後：フル適用
            EditorApplication.delayCall += () =>
            {
                HidMenuCore.ApplyHidden();
                StartBurst();
            };

            // リロード完了時：メニューが作り直されるのでキャッシュ分を再適用
            AssemblyReloadEvents.afterAssemblyReload += () =>
            {
                EditorApplication.delayCall += () =>
                {
                    HidMenuCore.Reapply();
                    StartBurst();
                };
            };

            // インポート等でプロジェクトが変わった時
            EditorApplication.projectChanged += StartBurst;

            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    EditorApplication.delayCall += () => { HidMenuCore.Reapply(); StartBurst(); };
            };

            EditorApplication.update += Tick;
        }

        static void StartBurst()
        {
            if (!HidMenuCore.HasTargets) return;
            s_burstEnd = EditorApplication.timeSinceStartup + BurstSeconds;
            s_nextTick = 0;
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now > s_burstEnd || now < s_nextTick) return;
            s_nextTick = now + BurstInterval;
            HidMenuCore.Reapply();
        }
    }
}
