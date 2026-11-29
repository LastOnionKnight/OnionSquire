using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using OnionSquire.Configuration;
using OnionSquire.Models;
using OnionSquire.Services;
using OnionSquire.Windows.Components;

namespace OnionSquire.Windows;

public sealed class MainWindow : Window
{
    private readonly Plugin plugin;
    private readonly PluginConfiguration configuration;
    private readonly ArmoireResolver armoireResolver;
    private readonly ItemCategorizer itemCategorizer;

    private static readonly string[] RoleNames =
    {
        "None / Manual",
        "Crafting Materials",
        "Gathering",
        "Food & Potions",
        "Gear & Glamour",
        "Miscellaneous"
    };

    public MainWindow(Plugin plugin) : base("OnionSquire###OnionSquireMainWindow")
    {
        this.plugin = plugin;
        this.configuration = plugin.Configuration;
        this.armoireResolver = plugin.ArmoireResolver;
        this.itemCategorizer = plugin.ItemCategorizer;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(560, 480),
            MaximumSize = new Vector2(1000, 950),
        };
        Flags = WindowChrome.Flags(plugin.GlassworkHost.Look, ImGuiWindowFlags.None);
    }

    public override void PreDraw()
    {
        WindowChrome.Push(plugin.GlassworkHost.Look);
    }

    public override void PostDraw()
    {
        WindowChrome.Pop(plugin.GlassworkHost.Look);
    }

    public override void Draw()
    {
        WindowChrome.DrawBody(plugin.GlassworkHost.Look);

        float scale = ImGuiHelpers.GlobalScale;
        var retainers = plugin.RetainerService.Retainers;
        string activeRetainer = plugin.BagSorterService.GetActiveRetainerName();
        var plan = plugin.BagSorterService.GetSortPlan();
        var cachedArmoire = plugin.ArrService.LoadCachedArmoireIds();

        // ── Header Status Strip ───────────────────────────────────────────
        DrawHeaderStrip(retainers.Count);

        ImGui.Spacing();

        // ── Top Summary Metric Tiles ──────────────────────────────────────
        DrawMetricTiles(retainers.Count, activeRetainer, plan.Count, cachedArmoire.Count);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (ImGui.BeginTabBar("OnionSquireTabs"))
        {
            if (ImGui.BeginTabItem("Retainer Roles"))
            {
                DrawRetainerRolesTab(retainers, activeRetainer, plan);
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Armoire Drawer"))
            {
                DrawArmoireTab(cachedArmoire, activeRetainer);
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Settings"))
            {
                DrawSettingsTab(retainers);
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }
    }

    private void DrawHeaderStrip(int retainerCount)
    {
        var cursor = ImGui.GetCursorScreenPos();
        ImGui.TextColored(Styling.TextStrong, "OnionSquire");
        ImGui.SameLine();
        ImGui.TextColored(Styling.TextDim, "· Smart Retainer & Armoire Steward");

        ImGui.SameLine(ImGui.GetContentRegionAvail().X - 320f * ImGuiHelpers.GlobalScale);

        // Status Pills
        Styling.StatusPill(
            plugin.AutoRetainerIpc.IsAvailable ? "AutoRetainer" : "AR Standby",
            plugin.AutoRetainerIpc.IsAvailable,
            Styling.AccentGreen);

        ImGui.SameLine();
        Styling.StatusPill(
            plugin.ArrService.IsArrInstalled ? "ARR" : "No ARR",
            plugin.ArrService.IsArrInstalled,
            Styling.AccentBlue);

        ImGui.SameLine();
        Styling.StatusPill(
            retainerCount > 0 ? $"{retainerCount} Retainers" : "No Retainers",
            retainerCount > 0,
            Styling.AccentGold);
    }

    private void DrawMetricTiles(int retainerCount, string activeRetainer, int matchedCount, int armoireCount)
    {
        float availWidth = ImGui.GetContentRegionAvail().X;
        float spacing = 8f * ImGuiHelpers.GlobalScale;
        float tileWidth = (availWidth - (spacing * 2f)) / 3f;

        string retainerDetail = !string.IsNullOrEmpty(activeRetainer) ? $"Active: {activeRetainer}" : "At Summoning Bell";
        MetricTile.Draw("RETAINERS", $"{retainerCount} Online", retainerDetail, Styling.AccentBlue, tileWidth);

        ImGui.SameLine(0, spacing);
        string matchDetail = matchedCount > 0 ? "Ready to deposit" : "Inventory clean";
        MetricTile.Draw("BAG ITEMS", $"{matchedCount} Matched", matchDetail, matchedCount > 0 ? Styling.AccentGreen : Styling.TextDim, tileWidth);

        ImGui.SameLine(0, spacing);
        string armoireDetail = $"{armoireResolver.TotalEligibleArmoireItems} Total Known";
        MetricTile.Draw("ARMOIRE", $"{armoireCount} Stored", armoireDetail, Styling.AccentGold, tileWidth);
    }

    private void DrawRetainerRolesTab(IReadOnlyList<RetainerInfo> retainers, string activeRetainer, List<SortPlanItem> plan)
    {
        float scale = ImGuiHelpers.GlobalScale;

        ImGui.Spacing();

        // Control strip: Header and refresh button
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Styling.AccentBlue, $"Configured Retainers ({retainers.Count} detected)");

        ImGui.SameLine();
        if (ImGui.SmallButton("🔄 Refresh Retainers"))
        {
            plugin.RetainerService.RefreshRetainers();
        }

        if (retainers.Count > 0 && !string.IsNullOrEmpty(retainers[0].Source))
        {
            ImGui.SameLine();
            ImGui.TextColored(Styling.TextDim, $"[{retainers[0].Source}]");
        }

        ImGui.Spacing();

        if (retainers.Count == 0)
        {
            DrawEmptyRetainerState();
            return;
        }

        // ── Retainer Cards List ─────────────────────────────────────────
        float listHeight = Math.Clamp(retainers.Count * 46f * scale, 120f, 260f * scale);
        if (ImGui.BeginChild("RetainerListScroll", new Vector2(0, listHeight), false, ImGuiWindowFlags.AlwaysVerticalScrollbar))
        {
            for (int i = 0; i < retainers.Count; i++)
            {
                var ret = retainers[i];
                DrawRetainerCard(i, ret, ret.Name == activeRetainer, scale);
            }
            ImGui.EndChild();
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        // ── Deposit Action Box ──────────────────────────────────────────
        DrawDepositActionBox(activeRetainer, plan, scale);
    }

    private void DrawRetainerCard(int index, RetainerInfo ret, bool isActive, float scale)
    {
        if (!configuration.RetainerRoles.TryGetValue(ret.Name, out var currentRole))
        {
            currentRole = RetainerRole.None;
        }

        var origin = ImGui.GetCursorScreenPos();
        float cardWidth = ImGui.GetContentRegionAvail().X - 4f;
        float cardHeight = 40f * scale;
        var end = new Vector2(origin.X + cardWidth, origin.Y + cardHeight);
        var dl = ImGui.GetWindowDrawList();

        // Border and card background (active retainer gets blue accent border)
        var bg = isActive ? Styling.CardBgHover : Styling.CardBg;
        var border = isActive ? Styling.AccentBlue : Styling.CardBorder;
        Styling.Card(dl, origin, end, 8f * scale, border, bg);

        float padX = 12f * scale;
        float lineY = origin.Y + (cardHeight * 0.28f);

        // # Number
        string numStr = $"#{index + 1}";
        dl.AddText(new Vector2(origin.X + padX, lineY), Styling.Col(Styling.TextDim), numStr);

        // Name
        float nameX = origin.X + padX + 26f * scale;
        dl.AddText(new Vector2(nameX, lineY), Styling.Col(Styling.TextStrong), ret.Name);

        // Job & Level Badge
        string jobAbbrev = ret.ClassJob > 0 ? plugin.RetainerService.GetJobAbbreviation(ret.ClassJob) : "---";
        string jobStr = $"{jobAbbrev} {ret.Level}";
        Vector4 jobCol = GetJobColor(ret.ClassJob);
        float jobX = nameX + 130f * scale;

        // Badge pill rect
        var jobSize = ImGui.CalcTextSize(jobStr);
        var jobMin = new Vector2(jobX - 4f, lineY - 2f);
        var jobMax = new Vector2(jobX + jobSize.X + 4f, lineY + jobSize.Y + 2f);
        dl.AddRectFilled(jobMin, jobMax, Styling.Col(new Vector4(jobCol.X, jobCol.Y, jobCol.Z, 0.20f)), 4f);
        dl.AddRect(jobMin, jobMax, Styling.Col(new Vector4(jobCol.X, jobCol.Y, jobCol.Z, 0.50f)), 4f);
        dl.AddText(new Vector2(jobX, lineY), Styling.Col(jobCol), jobStr);

        // Capacity Meter
        if (ret.ItemCount > 0 || isActive)
        {
            float capWidth = 70f * scale;
            float capX = jobMax.X + 16f * scale;
            var barMin = new Vector2(capX, lineY + 4f);
            var barMax = new Vector2(capX + capWidth, lineY + 12f);
            Styling.CapacityBar(dl, barMin, barMax, ret.ItemCount, 175);
            dl.AddText(new Vector2(barMax.X + 6f, lineY), Styling.Col(Styling.TextDim), $"{ret.ItemCount}/175");
        }

        // Active Retainer indicator badge
        if (isActive)
        {
            float actX = end.X - 250f * scale;
            var actSize = ImGui.CalcTextSize("ACTIVE BELL");
            dl.AddRectFilled(new Vector2(actX, lineY - 2f), new Vector2(actX + actSize.X + 8f, lineY + actSize.Y + 2f), Styling.Col(new Vector4(0.28f, 0.58f, 0.96f, 0.25f)), 4f);
            dl.AddText(new Vector2(actX + 4f, lineY), Styling.Col(Styling.AccentBlue), "ACTIVE BELL");
        }

        // Role combo box on the right
        float comboWidth = 160f * scale;
        ImGui.SetCursorScreenPos(new Vector2(end.X - comboWidth - 8f, origin.Y + 6f * scale));
        ImGui.SetNextItemWidth(comboWidth);
        int roleInt = (int)currentRole;
        if (ImGui.Combo($"##role_{ret.Name}_{index}", ref roleInt, RoleNames, RoleNames.Length))
        {
            configuration.RetainerRoles[ret.Name] = (RetainerRole)roleInt;
            configuration.Save();
        }

        ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + cardHeight + 4f * scale));
    }

    private void DrawDepositActionBox(string activeRetainer, List<SortPlanItem> plan, float scale)
    {
        var origin = ImGui.GetCursorScreenPos();
        float boxWidth = ImGui.GetContentRegionAvail().X;
        float boxHeight = 100f * scale;
        var end = new Vector2(origin.X + boxWidth, origin.Y + boxHeight);
        var dl = ImGui.GetWindowDrawList();

        Styling.Card(dl, origin, end, 10f * scale, Styling.CardBorder, Styling.CardBg);

        ImGui.SetCursorScreenPos(new Vector2(origin.X + 14f * scale, origin.Y + 10f * scale));

        if (plan.Count > 0)
        {
            ImGui.TextColored(Styling.AccentGreen, $"💼 {plan.Count} items matched in inventory:");
            ImGui.SameLine();
            var roleGroups = plan.GroupBy(p => p.Role).ToList();
            foreach (var group in roleGroups)
            {
                ImGui.SameLine();
                Styling.StatusPill($"{group.Key}: {group.Count()}", true, Styling.AccentGreen);
            }
        }
        else
        {
            ImGui.TextColored(Styling.TextMuted, "💼 No items in bags match configured retainer roles.");
        }

        ImGui.SetCursorScreenPos(new Vector2(origin.X + 14f * scale, origin.Y + 42f * scale));

        bool isSorting = plugin.BagSorterService.IsSorting;
        if (isSorting)
        {
            ImGui.BeginDisabled();
            ImGui.Button("⏳ Depositing Items...", new Vector2(200 * scale, 34 * scale));
            ImGui.EndDisabled();

            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.Button, Styling.AccentCrimson);
            if (ImGui.Button("❌ Cancel Sort", new Vector2(110 * scale, 34 * scale)))
            {
                plugin.BagSorterService.CancelSort();
            }
            ImGui.PopStyleColor();
        }
        else
        {
            string buttonLabel = !string.IsNullOrEmpty(activeRetainer)
                ? $"📥 Deposit into {activeRetainer}"
                : "📥 Deposit Bags into Retainers";

            ImGui.PushStyleColor(ImGuiCol.Button, plan.Count > 0 ? Styling.CardBgHover : Styling.TrackBg);
            if (ImGui.Button(buttonLabel, new Vector2(250 * scale, 34 * scale)))
            {
                plugin.BagSorterService.ExecuteSort();
            }
            ImGui.PopStyleColor();
        }

        if (!string.IsNullOrEmpty(plugin.BagSorterService.StatusMessage))
        {
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Styling.TextMuted, $"Status: {plugin.BagSorterService.StatusMessage}");
        }

        ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + boxHeight + 8f * scale));
    }

    private void DrawArmoireTab(HashSet<uint> cachedArmoire, string activeRetainer)
    {
        float scale = ImGuiHelpers.GlobalScale;
        ImGui.Spacing();

        ImGui.TextWrapped("Scan retainers for seasonal events, achievements, and job artifact armor eligible for the Inn Armoire.");
        ImGui.Spacing();

        int freeSlots = plugin.BagSorterService.GetFreePlayerInventorySlots();
        var cachedRetainers = plugin.ArrService.LoadCachedRetainers();

        var foundList = new List<(string RetainerName, string ItemName)>();
        foreach (var kvp in cachedRetainers)
        {
            foreach (var itemId in kvp.Value.ItemIds)
            {
                if (armoireResolver.IsArmoireEligible(itemId) && !cachedArmoire.Contains(itemId))
                {
                    foundList.Add((kvp.Value.Name, itemCategorizer.GetItemName(itemId)));
                }
            }
        }

        // Armoire Metric Tiles
        float availWidth = ImGui.GetContentRegionAvail().X;
        float spacing = 8f * scale;
        float tileWidth = (availWidth - (spacing * 2f)) / 3f;

        MetricTile.Draw("IN VAULT", $"{cachedArmoire.Count} Items", "Safely Stored", Styling.AccentGreen, tileWidth);
        ImGui.SameLine(0, spacing);
        MetricTile.Draw("DETECTED IN RETAINERS", $"{foundList.Count} Items", "Move to Vault", foundList.Count > 0 ? Styling.AccentGold : Styling.TextDim, tileWidth);
        ImGui.SameLine(0, spacing);
        MetricTile.Draw("PLAYER INVENTORY", $"{freeSlots} / 140", freeSlots > 10 ? "Capacity OK" : "Almost Full", freeSlots > 10 ? Styling.AccentBlue : Styling.AccentCrimson, tileWidth);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        bool autoDraw = configuration.AutoDrawArmoireOnRetainerOpen;
        if (ImGui.Checkbox("Automatically pull Armoire items into my bags when a retainer is opened", ref autoDraw))
        {
            configuration.AutoDrawArmoireOnRetainerOpen = autoDraw;
            configuration.Save();
        }

        ImGui.Spacing();

        if (!string.IsNullOrEmpty(activeRetainer))
        {
            var activeItems = plugin.BagSorterService.GetActiveRetainerArmoireItems();
            ImGui.TextColored(Styling.AccentBlue, $"Active Retainer: {activeRetainer}");

            if (activeItems.Count > 0)
            {
                ImGui.TextColored(Styling.AccentGold, $"Found {activeItems.Count} Armoire-eligible items in {activeRetainer}'s bags:");
                foreach (var item in activeItems)
                {
                    ImGui.BulletText(item.itemName);
                }

                ImGui.Spacing();
                bool isSorting = plugin.BagSorterService.IsSorting;
                if (isSorting)
                {
                    ImGui.BeginDisabled();
                    ImGui.Button("⏳ Pulling Items...", new Vector2(260 * scale, 34 * scale));
                    ImGui.EndDisabled();
                }
                else
                {
                    if (ImGui.Button($"🧳 Pull {activeItems.Count} Armoire Items into Inventory", new Vector2(260 * scale, 34 * scale)))
                    {
                        plugin.BagSorterService.DrawArmoireFromActiveRetainer();
                    }
                }
            }
            else
            {
                ImGui.TextColored(Styling.TextDim, $"No armoire-eligible items found in {activeRetainer}.");
            }
        }
        else
        {
            ImGui.TextColored(Styling.AccentGold, "💡 Select any retainer at the Summoning Bell (or run AutoRetainer) to automatically pull Armoire items.");
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (foundList.Count > 0)
        {
            ImGui.TextColored(Styling.AccentGold, $"Found {foundList.Count} Armoire items waiting across retainers:");
            foreach (var (retName, itemName) in foundList)
            {
                ImGui.BulletText($"{itemName} (in {retName})");
            }
        }
        else
        {
            ImGui.TextColored(Styling.TextDim, $"All items across your {cachedRetainers.Count} cached retainers are already in the Armoire or not eligible.");
        }
    }

    private void DrawSettingsTab(IReadOnlyList<RetainerInfo> retainers)
    {
        ImGui.Spacing();

        bool autoDraw = configuration.AutoDrawArmoireOnRetainerOpen;
        if (ImGui.Checkbox("Automatically pull Armoire items into my bags when a retainer is opened", ref autoDraw))
        {
            configuration.AutoDrawArmoireOnRetainerOpen = autoDraw;
            configuration.Save();
        }

        ImGui.Spacing();

        bool autoCheck = configuration.AutoCheckArmoireOnBellOpen;
        if (ImGui.Checkbox("Automatically check for Armoire items when summoning bell opens", ref autoCheck))
        {
            configuration.AutoCheckArmoireOnBellOpen = autoCheck;
            configuration.Save();
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.TextColored(Styling.AccentBlue, "Retainer Discovery Status:");
        ImGui.TextUnformatted($"Total Retainers: {retainers.Count}");
        if (retainers.Count > 0)
        {
            ImGui.TextColored(Styling.TextDim, $"Discovery Source: {retainers[0].Source}");
            for (int i = 0; i < retainers.Count; i++)
            {
                var r = retainers[i];
                string job = plugin.RetainerService.GetJobAbbreviation(r.ClassJob);
                ImGui.BulletText($"{r.Name} (ID: {r.RetainerId}) - {job} Lv {r.Level}");
            }
        }
    }

    private void DrawEmptyRetainerState()
    {
        ImGui.Spacing();
        ImGui.TextColored(Styling.AccentGold, "No retainers detected yet.");
        ImGui.Spacing();
        ImGui.TextWrapped("Interact with any Summoning Bell in-game, or make sure AutoRetainer or A Realm Reorganized is enabled. OnionSquire will automatically detect and populate your retainers.");
        ImGui.Spacing();
        if (ImGui.Button("🔍 Scan for Retainers", new Vector2(180, 28)))
        {
            plugin.RetainerService.RefreshRetainers();
        }
    }

    private static Vector4 GetJobColor(byte classJobId) => classJobId switch
    {
        1 or 3 or 19 or 21 or 32 or 37 => new Vector4(0.35f, 0.65f, 1.0f, 1.0f),  // Tanks (Blue)
        6 or 24 or 28 or 33 or 40 => new Vector4(0.35f, 0.85f, 0.50f, 1.0f),       // Healers (Green)
        8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 => new Vector4(0.75f, 0.55f, 0.95f, 1.0f), // Crafters (Amethyst)
        16 or 17 or 18 => new Vector4(0.20f, 0.85f, 0.85f, 1.0f),                 // Gatherers (Teal)
        _ => new Vector4(0.95f, 0.45f, 0.45f, 1.0f)                                 // DPS / Other (Coral)
    };
}
