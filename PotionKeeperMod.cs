using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using System.Collections.Generic;
using System.Linq;

namespace PotionKeeperMod;

[ModInitializer(nameof(Initialize))]
public class PotionKeeperMod
{
    // 每页显示的药水数量（默认3个）
    public const int PotionsPerPage = 5;

    // 最大药水栏位数量（比如9个）
    public const int MaxPotionSlots = 100;

    // 当前显示的页码（从0开始）
    public static int CurrentPage { get; set; } = 0;

    // 存储所有药水栏位的引用
    public static List<NPotionHolder> AllHolders { get; set; } = new List<NPotionHolder>();

    // 存储容器引用
    public static NPotionContainer? CurrentContainer { get; set; }

    /// <summary>
    /// 检查是否在多人模式中
    /// </summary>
    public static bool IsMultiplayer()
    {
        try
        {
            var runManager = RunManager.Instance;
            if (runManager?.NetService != null)
            {
                return runManager.NetService.Type.IsMultiplayer();
            }
        }
        catch
        {
            // 忽略异常，默认返回false
        }
        return false;
    }

    public static void Initialize()
    {
        Log.Info("PotionKeeperMod 初始化中...");

        // 检查是否在多人模式中
        if (IsMultiplayer())
        {
            Log.Info("检测到多人模式，禁用 PotionKeeperMod");
            return;
        }

        var harmony = new Harmony("potion.keeper.mod");

        // 补丁 Player 构造函数来增加最大药水数量
        var playerCtor = typeof(Player).GetConstructor(
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null,
            new[] {
                typeof(CharacterModel), typeof(ulong), typeof(int), typeof(int),
                typeof(int), typeof(int), typeof(int), typeof(int), typeof(RelicGrabBag),
                typeof(UnlockState), typeof(List<ModelId>), typeof(List<ModelId>),
                typeof(List<string>), typeof(List<ModelId>), typeof(List<ModelId>)
            },
            null);

        if (playerCtor != null)
        {
            var postfix = typeof(PotionKeeperMod).GetMethod(nameof(OnPlayerConstructed));
            harmony.Patch(playerCtor, postfix: new HarmonyMethod(postfix));
            Log.Info("成功补丁 Player 构造函数");
        }
        else
        {
            Log.Info("警告：未找到 Player 构造函数");
        }

        // 补丁 NPotionContainer 来添加箭头按钮
        var potionContainerReady = typeof(NPotionContainer).GetMethod("_Ready", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (potionContainerReady != null)
        {
            var postfix = typeof(PotionKeeperMod).GetMethod(nameof(OnPotionContainerReady));
            harmony.Patch(potionContainerReady, postfix: new HarmonyMethod(postfix));
        }

        // 补丁 NRun 的 SetCurrentRoom 方法来在进入新房间时整理药水
        var setRoomMethod = typeof(NRun).GetMethod(nameof(NRun.SetCurrentRoom));
        if (setRoomMethod != null)
        {
            var postfix = typeof(PotionKeeperMod).GetMethod(nameof(OnSetCurrentRoom));
            harmony.Patch(setRoomMethod, postfix: new HarmonyMethod(postfix));
            Log.Info("成功补丁 NRun.SetCurrentRoom 方法");
        }
        else
        {
            Log.Info("警告：未找到 NRun.SetCurrentRoom 方法");
        }

        Log.Info("PotionKeeperMod 初始化完成");
    }

    public static void OnPlayerConstructed(Player __instance)
    {
        // 多人模式中跳过
        if (IsMultiplayer()) return;

        Log.Info($"Player 构造函数被调用，当前药水栏位: {__instance.MaxPotionCount}");

        int targetSlots = MaxPotionSlots;
        int currentSlots = __instance.MaxPotionCount;

        if (currentSlots < targetSlots)
        {
            int additionalSlots = targetSlots - currentSlots;
            for (int i = 0; i < additionalSlots; i++)
            {
                __instance.AddToMaxPotionCount(1);
            }
            Log.Info($"玩家药水栏位已从 {currentSlots} 增加到 {__instance.MaxPotionCount}");
        }
    }

    public static void OnPotionContainerReady(NPotionContainer __instance)
    {
        // 多人模式中跳过
        if (IsMultiplayer()) return;

        Log.Info("PotionContainer 就绪，添加左右箭头和页码显示...");
        CurrentContainer = __instance;
        Callable.From(() => SetupPotionContainer(__instance)).CallDeferred();
    }

    public static void OnSetCurrentRoom(Control? node)
    {
        // 多人模式中跳过
        if (IsMultiplayer()) return;

        if (node != null)
        {
            Log.Info("进入新房间，整理药水栏位...");
            OrganizePotionsAtEndOfRoom();
        }
    }

    public static void SetupPotionContainer(NPotionContainer container)
    {
        AllHolders = GetPotionHolders(container);

        if (AllHolders.Count == 0)
        {
            Log.Info("警告：没有找到药水栏位");
            return;
        }

        Log.Info($"找到 {AllHolders.Count} 个药水栏位");

        // 获取或创建箭头容器
        var arrowContainer = container.GetNodeOrNull<Control>("ArrowContainer");
        if (arrowContainer != null)
        {
            arrowContainer.QueueFree();
        }

        // 获取药水栏位的父容器，用于定位
        var potionHoldersParent = AllHolders.FirstOrDefault()?.GetParent() as Control;
        if (potionHoldersParent == null) return;

        // 创建箭头容器 - 放在药水栏位父容器的兄弟位置，而不是覆盖在上面
        arrowContainer = new Control
        {
            Name = "ArrowContainer",
            LayoutMode = 1,
            AnchorsPreset = (int)Control.LayoutPreset.TopLeft,
            MouseFilter = Control.MouseFilterEnum.Pass
        };
        // 将箭头容器添加到药水栏位的父容器的父容器中，与药水栏位同级
        potionHoldersParent.AddChild(arrowContainer);

        // 计算药水栏位的实际位置和大小
        var firstHolder = AllHolders.FirstOrDefault();
        if (firstHolder == null) return;

        float holderWidth = firstHolder.Size.X;
        float holderHeight = firstHolder.Size.Y;
        float spacing = 8; // 药水之间的间距
        float totalWidth = PotionsPerPage * holderWidth + (PotionsPerPage - 1) * spacing;

        // 创建左箭头按钮 - 放在第一个药水的左侧，缩小尺寸避免覆盖
        var leftArrow = CreateArrowButton("LeftArrow", "◀");
        leftArrow.Position = new Vector2(-22, holderHeight / 2 - 12);
        leftArrow.Size = new Vector2(20, 24);
        leftArrow.CustomMinimumSize = new Vector2(20, 24);
        leftArrow.Pressed += () => OnArrowClicked(container, -1);
        arrowContainer.AddChild(leftArrow);

        // 创建右箭头按钮 - 放在最后一个药水的右侧
        var rightArrow = CreateArrowButton("RightArrow", "▶");
        rightArrow.Position = new Vector2(totalWidth + 2, holderHeight / 2 - 12);
        rightArrow.Size = new Vector2(20, 24);
        rightArrow.CustomMinimumSize = new Vector2(20, 24);
        rightArrow.Pressed += () => OnArrowClicked(container, 1);
        arrowContainer.AddChild(rightArrow);

        // 创建页码显示 - 放在药水栏位下方中央
        var pageLabel = new Label
        {
            Name = "PageLabel",
            Position = new Vector2(totalWidth / 2 - 12, holderHeight + 2),
            Size = new Vector2(24, 16),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        pageLabel.AddThemeFontSizeOverride("font_size", 10);
        pageLabel.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 1f));
        arrowContainer.AddChild(pageLabel);

        // 初始排序和显示
        SortPotionsByAvailability();
        UpdatePageDisplay(container);

        Log.Info("左右箭头和页码显示添加完成");
    }

    private static Button CreateArrowButton(string name, string text)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            CustomMinimumSize = new Vector2(24, 36),
            Size = new Vector2(24, 36)
        };

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.15f, 0.15f, 0.15f, 0.9f),
            BorderColor = new Color(0.6f, 0.6f, 0.6f, 1f),
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2
        };
        button.AddThemeStyleboxOverride("normal", style);

        var hoverStyle = new StyleBoxFlat
        {
            BgColor = new Color(0.35f, 0.35f, 0.35f, 0.95f),
            BorderColor = new Color(0.9f, 0.9f, 0.9f, 1f),
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2
        };
        button.AddThemeStyleboxOverride("hover", hoverStyle);

        var pressedStyle = new StyleBoxFlat
        {
            BgColor = new Color(0.5f, 0.5f, 0.5f, 1f),
            BorderColor = new Color(1f, 1f, 1f, 1f),
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2
        };
        button.AddThemeStyleboxOverride("pressed", pressedStyle);

        button.AddThemeFontSizeOverride("font_size", 14);
        button.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 1f));

        return button;
    }

    private static void OnArrowClicked(NPotionContainer container, int direction)
    {
        int totalPages = (AllHolders.Count + PotionsPerPage - 1) / PotionsPerPage;
        int newPage = CurrentPage + direction;

        if (newPage < 0) newPage = totalPages - 1;
        if (newPage >= totalPages) newPage = 0;

        CurrentPage = newPage;
        UpdatePageDisplay(container);

        Log.Info($"切换到第 {CurrentPage + 1} 页");
    }

    private static void SortPotionsByAvailability()
    {
        // 按是否有药水排序：有药水的排在前面
        var sortedHolders = AllHolders
            .OrderByDescending(h => h.HasPotion)
            .ThenBy(h => AllHolders.IndexOf(h))
            .ToList();

        // 重新排序 AllHolders 列表
        AllHolders = sortedHolders;

        // 重新设置父节点顺序（这会影响显示顺序）
        var parent = AllHolders.FirstOrDefault()?.GetParent();
        if (parent != null)
        {
            foreach (var holder in AllHolders)
            {
                // 将 holder 移到父节点的最后，实现重新排序
                parent.MoveChild(holder, -1);
            }
        }

        Log.Info("药水栏位已按可用性排序");
    }

    /// <summary>
    /// 在房间结束时整理药水，将所有药水移动到前面的空位
    /// </summary>
    public static void OrganizePotionsAtEndOfRoom()
    {
        if (AllHolders.Count == 0 || CurrentContainer == null)
        {
            return;
        }

        Log.Info("开始整理药水栏位...");

        // 获取所有有药水的栏位和空栏位
        var holdersWithPotions = AllHolders.Where(h => h.HasPotion).ToList();
        var emptyHolders = AllHolders.Where(h => !h.HasPotion).ToList();

        if (holdersWithPotions.Count == 0)
        {
            Log.Info("没有药水需要整理");
            return;
        }

        // 重新排序：有药水的排在前面，空栏位排在后面
        var sortedHolders = new List<NPotionHolder>();
        sortedHolders.AddRange(holdersWithPotions);
        sortedHolders.AddRange(emptyHolders);

        // 更新 AllHolders 列表
        AllHolders = sortedHolders;

        // 重新设置父节点顺序
        var parent = AllHolders.FirstOrDefault()?.GetParent();
        if (parent != null)
        {
            foreach (var holder in AllHolders)
            {
                parent.MoveChild(holder, -1);
            }
        }

        // 重置到第一页
        CurrentPage = 0;

        // 刷新显示
        Callable.From(() => {
            if (CurrentContainer != null)
            {
                UpdatePageDisplay(CurrentContainer);
            }
        }).CallDeferred();

        Log.Info($"药水整理完成：{holdersWithPotions.Count} 个药水已移到前面");
    }

    private static void UpdatePageDisplay(NPotionContainer container)
    {
        // 计算有药水的页数
        var pagesWithPotions = new HashSet<int>();
        for (int i = 0; i < AllHolders.Count; i++)
        {
            if (AllHolders[i].HasPotion)
            {
                pagesWithPotions.Add(i / PotionsPerPage);
            }
        }

        // 如果当前页没有药水，且不是第一页，则自动切换到第一页
        if (!pagesWithPotions.Contains(CurrentPage) && CurrentPage != 0)
        {
            CurrentPage = 0;
        }

        // 计算总页数（只计算有药水的页）
        int totalPages = pagesWithPotions.Count > 0 ? pagesWithPotions.Max() + 1 : 1;

        // 更新页码标签
        var arrowContainer = container.GetNodeOrNull<Control>("ArrowContainer");
        if (arrowContainer != null)
        {
            var pageLabel = arrowContainer.GetNodeOrNull<Label>("PageLabel");
            if (pageLabel != null)
            {
                // 如果当前页没有药水，则不显示页码
                if (!pagesWithPotions.Contains(CurrentPage))
                {
                    pageLabel.Text = "";
                }
                else
                {
                    pageLabel.Text = $"{CurrentPage + 1}/{totalPages}";
                }
            }

            // 控制箭头的显示：如果只有一页有药水，则不显示箭头
            var leftArrow = arrowContainer.GetNodeOrNull<Button>("LeftArrow");
            var rightArrow = arrowContainer.GetNodeOrNull<Button>("RightArrow");

            bool showArrows = pagesWithPotions.Count > 1 || (pagesWithPotions.Count == 1 && pagesWithPotions.Max() > 0);
            if (leftArrow != null) leftArrow.Visible = showArrows;
            if (rightArrow != null) rightArrow.Visible = showArrows;
        }

        // 显示当前页的药水，隐藏其他页的
        for (int i = 0; i < AllHolders.Count; i++)
        {
            int pageIndex = i / PotionsPerPage;
            bool shouldShow = pageIndex == CurrentPage;
            AllHolders[i].Visible = shouldShow;
        }

        // 重新排列可见的药水栏位
        ArrangeVisibleHolders();
    }

    private static void ArrangeVisibleHolders()
    {
        float spacing = 8;
        int visibleIndex = 0;

        foreach (var holder in AllHolders)
        {
            if (holder.Visible)
            {
                holder.Position = new Vector2(visibleIndex * (holder.Size.X + spacing), 0);
                visibleIndex++;
            }
        }
    }

    private static List<NPotionHolder> GetPotionHolders(NPotionContainer container)
    {
        var holders = new List<NPotionHolder>();
        var marginContainer = container.GetNodeOrNull<Control>("MarginContainer");
        if (marginContainer != null)
        {
            var potionHolders = marginContainer.GetNodeOrNull<Control>("PotionHolders");
            if (potionHolders != null)
            {
                foreach (var child in potionHolders.GetChildren())
                {
                    if (child is NPotionHolder holder)
                    {
                        holders.Add(holder);
                    }
                }
            }
        }
        return holders;
    }

    public static List<NPotionHolder> GetCurrentPageHolders()
    {
        int startIndex = CurrentPage * PotionsPerPage;
        return AllHolders.Skip(startIndex).Take(PotionsPerPage).ToList();
    }
}
