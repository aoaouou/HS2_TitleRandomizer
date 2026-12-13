using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Manager;

namespace HS2TitleRandomizer
{
    /// <summary>
    /// Picks a random user character card every time the title scene loads its character.
    /// Hooks TitleScene.LoadChara() and temporarily overrides TitleData so the vanilla
    /// loader reads a randomly chosen card instead of the fixed one configured in settings.
    /// Cards in subfolders work because we pass an absolute path, which the vanilla
    /// ChaFileControl.ConvertCharaFilePath returns as-is.
    /// </summary>
    [BepInPlugin(Guid, "标题随机角色 · HS2 Title Randomizer", Version)]
    public class TitleRandomizerPlugin : BaseUnityPlugin
    {
        public const string Guid = "hs2.title.randomizer";
        public const string Version = "1.0.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> IncludeSubfolders;
        internal static ConfigEntry<bool> ExcludeAutosave;
        internal static ConfigEntry<string> Gender; // female / male / both

        internal static string PickedPath;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("设置", "启用随机角色", true,
                "每次进入标题界面时，从角色卡里随机抽一张显示（关掉则恢复用设置里指定的固定角色）。");
            IncludeSubfolders = Config.Bind("设置", "包含子文件夹", true,
                "递归搜索所有子文件夹里的角色卡（角色卡通常都放在子文件夹里）。");
            ExcludeAutosave = Config.Bind("设置", "排除自动存档", true,
                "跳过 _autosave 目录里的自动存档卡。");
            Gender = Config.Bind("设置", "性别范围", "female",
                "从哪类角色卡里抽：填 female（女）/ male（男）/ both（男女都要），用英文小写。");

            var harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Hooks));
            Logger.LogInfo("标题随机角色已加载 (v" + Version + ")。");
        }

        private static string[] CardFolders()
        {
            var ud = Path.Combine(Paths.GameRootPath, "UserData", "chara");
            var list = new List<string>();
            var g = (Gender.Value ?? "female").Trim().ToLowerInvariant();
            if (g == "female" || g == "both") list.Add(Path.Combine(ud, "female"));
            if (g == "male" || g == "both") list.Add(Path.Combine(ud, "male"));
            return list.ToArray();
        }

        internal static string PickRandomCard()
        {
            try
            {
                var candidates = new List<string>();
                var opt = IncludeSubfolders.Value ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                foreach (var folder in CardFolders())
                {
                    if (!Directory.Exists(folder)) continue;
                    foreach (var f in Directory.GetFiles(folder, "*.png", opt))
                    {
                        if (ExcludeAutosave.Value &&
                            f.IndexOf("_autosave", StringComparison.OrdinalIgnoreCase) >= 0)
                            continue;
                        candidates.Add(f);
                    }
                }
                if (candidates.Count == 0)
                {
                    Log?.LogWarning("No character cards found to pick from.");
                    return null;
                }
                var pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                Log?.LogInfo($"Picked random title card: {pick} (from {candidates.Count} cards)");
                return pick;
            }
            catch (Exception e)
            {
                Log?.LogWarning("Failed to pick random card: " + e.Message);
                return null;
            }
        }

        private static class Hooks
        {
            [HarmonyPrefix]
            [HarmonyPatch(typeof(global::HS2.TitleScene), "LoadChara")]
            private static void LoadCharaPrefix()
            {
                PickedPath = null;
                if (Enabled == null || !Enabled.Value) return;
                var data = Manager.Config.TitleData;
                if (data == null) return;

                var pick = PickRandomCard();
                if (string.IsNullOrEmpty(pick)) return;

                // Force the vanilla loader to use our random card. Absolute path is returned
                // as-is by ConvertCharaFilePath, so subfolder cards load fine.
                data.isTitleCharaLoad = true;
                data.isUseUserCharaCard = true;
                data.charaCardFileNameFullPath = pick;
                PickedPath = pick;
            }
        }
    }
}
