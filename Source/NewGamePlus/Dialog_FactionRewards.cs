using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class Dialog_FactionRewards : Window
    {
        private const float RowHeight = 40f;
        private const float IconSize = 30f;
        private const float CheckboxSize = 24f;
        private const float ColumnWidth = 110f;
        private const float CustomColumnWidth = 90f;

        private readonly List<FactionDef> factions;

        private Vector2 scrollPosition;

        public override Vector2 InitialSize => new Vector2(700f, 560f);

        public Dialog_FactionRewards()
        {
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;

            factions = DefDatabase<FactionDef>.AllDefsListForReading
                .Where(Listed)
                .OrderByDescending(f => f.configurationListOrderPriority)
                .ThenBy(f => f.label)
                .ToList();
        }

        private static bool CanGiveGoodwill(FactionDef faction)
        {
            return !faction.permanentEnemy;
        }

        private static bool CanGiveHonor(FactionDef faction)
        {
            return ModsConfig.RoyaltyActive && faction.HasRoyalTitles;
        }

        private static bool Listed(FactionDef faction)
        {
            return !faction.isPlayer && !faction.hidden && (CanGiveGoodwill(faction) || CanGiveHonor(faction));
        }

        public override void DoWindowContents(Rect inRect)
        {
            GeneralSettings settings = PersistentStore.General;
            Profile data = PersistentStore.Profile;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 36f), "NGP_FactionRewardsTitle".Translate());

            Text.Font = GameFont.Small;
            string description = "NGP_FactionRewardsDesc".Translate();
            float descriptionHeight = Text.CalcHeight(description, inRect.width);
            GUI.color = Color.gray;
            Widgets.Label(new Rect(0f, 40f, inRect.width, descriptionHeight), description);
            GUI.color = Color.white;

            float y = 40f + descriptionHeight + 8f;
            float listWidth = inRect.width - 16f;
            float honorX = listWidth - ColumnWidth;
            float goodwillX = honorX - ColumnWidth;
            float customX = goodwillX - CustomColumnWidth;

            DrawHeader(y, customX, goodwillX, honorX);
            y += Text.LineHeight + 4f;

            Rect everyoneRow = new Rect(0f, y, listWidth, RowHeight);
            Widgets.DrawLightHighlight(everyoneRow);
            DrawName(everyoneRow, null, "NGP_AllOtherFactions".Translate(), "NGP_AllOtherFactionsTip".Translate());
            DrawCheckbox(goodwillX, y, ref settings.allowGoodwillRewards, disabled: false);
            if (ModsConfig.RoyaltyActive)
            {
                DrawCheckbox(honorX, y, ref settings.allowRoyalFavorRewards, disabled: false);
            }

            y += RowHeight + 4f;

            Rect outRect = new Rect(0f, y, inRect.width, inRect.height - y - CloseButSize.y - 8f);
            Rect viewRect = new Rect(0f, 0f, listWidth, factions.Count * RowHeight);
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);

            for (int i = 0; i < factions.Count; i++)
            {
                FactionDef faction = factions[i];
                float rowY = i * RowHeight;
                Rect row = new Rect(0f, rowY, listWidth, RowHeight);

                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                DrawName(row, faction, faction.LabelCap, faction.Description);

                FactionRewardOverride custom = data.FactionRewardFor(faction);
                bool isCustom = custom != null;
                bool wasCustom = isCustom;
                DrawCheckbox(customX, rowY, ref isCustom, disabled: false, columnWidth: CustomColumnWidth);

                if (isCustom != wasCustom)
                {
                    if (isCustom)
                    {
                        custom = new FactionRewardOverride
                        {
                            faction = faction,
                            goodwill = settings.allowGoodwillRewards,
                            honor = settings.allowRoyalFavorRewards
                        };
                        data.factionRewards.Add(custom);
                    }
                    else
                    {
                        data.factionRewards.Remove(custom);
                        custom = null;
                    }
                }

                if (CanGiveGoodwill(faction))
                {
                    if (custom != null)
                    {
                        DrawCheckbox(goodwillX, rowY, ref custom.goodwill, disabled: false);
                    }
                    else
                    {
                        bool inherited = settings.allowGoodwillRewards;
                        DrawCheckbox(goodwillX, rowY, ref inherited, disabled: true);
                    }
                }

                if (CanGiveHonor(faction))
                {
                    if (custom != null)
                    {
                        DrawCheckbox(honorX, rowY, ref custom.honor, disabled: false);
                    }
                    else
                    {
                        bool inherited = settings.allowRoyalFavorRewards;
                        DrawCheckbox(honorX, rowY, ref inherited, disabled: true);
                    }
                }
            }

            Widgets.EndScrollView();
        }

        private static void DrawHeader(float y, float customX, float goodwillX, float honorX)
        {
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.gray;

            Rect customRect = new Rect(customX, y, CustomColumnWidth, Text.LineHeight);
            Widgets.Label(customRect, "NGP_RewardsCustom".Translate());
            TooltipHandler.TipRegionByKey(customRect, "NGP_RewardsCustomTip");

            Widgets.Label(new Rect(goodwillX, y, ColumnWidth, Text.LineHeight), "NGP_RewardsGoodwill".Translate());
            if (ModsConfig.RoyaltyActive)
            {
                Widgets.Label(new Rect(honorX, y, ColumnWidth, Text.LineHeight), "NGP_RewardsHonor".Translate());
            }

            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private static void DrawName(Rect row, FactionDef faction, string label, string tip)
        {
            if (faction != null)
            {
                Texture2D icon = faction.FactionIcon;
                if (icon != null)
                {
                    GUI.color = faction.DefaultColor;
                    GUI.DrawTexture(new Rect(row.x + 4f, row.y + (RowHeight - IconSize) / 2f, IconSize, IconSize), icon);
                    GUI.color = Color.white;
                }
            }

            Rect labelRect = new Rect(row.x + IconSize + 14f, row.y, 300f, RowHeight);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = TextAnchor.UpperLeft;

            if (!tip.NullOrEmpty() && Mouse.IsOver(labelRect))
            {
                Widgets.DrawHighlight(labelRect);
                TooltipHandler.TipRegion(labelRect, tip);
            }
        }

        private static void DrawCheckbox(float columnX, float rowY, ref bool value, bool disabled, float columnWidth = ColumnWidth)
        {
            Widgets.Checkbox(
                x: columnX + (columnWidth - CheckboxSize) / 2f,
                y: rowY + (RowHeight - CheckboxSize) / 2f,
                checkOn: ref value,
                size: CheckboxSize,
                disabled: disabled);
        }
    }
}
