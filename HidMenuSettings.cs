using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace nur_ieren.HidMenu
{
    /// <summary>
    /// 非表示設定の保存先。UserSettings/nur_ieren/HidMenu.asset に保存されます
    /// （Assets外なので再インポートが発生しません）。
    /// </summary>
    [FilePath("UserSettings/nur_ieren/HidMenu.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class HidMenuSettings : ScriptableSingleton<HidMenuSettings>
    {
        public List<string> hiddenPaths = new List<string>();   // 個別に隠すメニュー
        public List<string> hiddenGroups = new List<string>();  // 最上位メニューごと隠す

        public void SaveSettings()
        {
            try
            {
                Save(true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HidMenu] 設定の保存に失敗: " + e.Message);
            }
        }
    }
}
