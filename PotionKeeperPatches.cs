using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using System.Linq;

namespace PotionKeeperMod;

/// <summary>
/// 补丁 NPotionContainer 来确保正确初始化
/// </summary>
[HarmonyPatch(typeof(NPotionContainer))]
public class PotionKeeperContainerPatches
{
    /// <summary>
    /// 在初始化时确保有足够多的药水栏位
    /// </summary>
    [HarmonyPatch(nameof(NPotionContainer.Initialize))]
    [HarmonyPostfix]
    public static void PostfixInitialize(NPotionContainer __instance)
    {
        Log.Info("NPotionContainer 初始化完成，确保药水栏位显示正确");
        // 延迟更新显示
        Callable.From(() => PotionKeeperMod.SetupPotionContainer(__instance)).CallDeferred();
    }
}
