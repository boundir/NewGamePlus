using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class WorldTabUI
    {
        private const float RowHeight = 34f;
        private const float LabelWidth = 190f;
        private const float FactionRowHeight = 30f;

        private static readonly float[] PlanetCoverages = { 0.3f, 0.5f, 1f };

        private static Vector2 factionScroll;

        public static void Draw(Rect rect)
        {
            StoredWorldSettings stored = PersistentStore.Profile.world;
            if (!stored.seeded)
            {
                stored.SeedUntouched();
            }

            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            string description = "NGP_WorldTabDesc".Translate();
            float descriptionHeight = Text.CalcHeight(description, rect.width);
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, descriptionHeight), description);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            float y = rect.y + descriptionHeight + 8f;
            Widgets.CheckboxLabeled(new Rect(rect.x, y, Mathf.Min(rect.width, 420f), 26f), "NGP_WorldEnable".Translate(), ref stored.enabled);
            y += 34f;

            Rect footer = new Rect(rect.x, rect.yMax - 34f, rect.width, 30f);
            float bodyHeight = footer.y - y - 8f;
            float leftWidth = rect.width * 0.55f - 12f;

            DrawPlanet(new Rect(rect.x, y, leftWidth, bodyHeight), stored);
            DrawFactions(new Rect(rect.x + leftWidth + 24f, y, rect.width - leftWidth - 24f, bodyHeight), stored);

            float buttonWidth = (footer.width - 20f) / 3f;
            Rect captureRect = new Rect(footer.x, footer.y, buttonWidth, 30f);
            Rect resetRect = new Rect(footer.xMax - buttonWidth, footer.y, buttonWidth, 30f);

            bool hasWorld = Current.Game != null && Find.World != null;
            if (Utils.DisableableButton(captureRect, "NGP_CaptureFromGame".Translate(), hasWorld))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("NGP_ConfirmCaptureWorld".Translate(), delegate
                {
                    stored.CaptureFrom(Find.World);
                    PersistentStore.Save();
                }));
            }

            if (Widgets.ButtonText(resetRect, "NGP_ResetToVanilla".Translate()))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("NGP_ConfirmResetWorld".Translate(), delegate
                {
                    stored.Reset();
                    PersistentStore.Save();
                }));
            }
        }

        private static void DrawPlanet(Rect rect, StoredWorldSettings stored)
        {
            float y = rect.y;
            float controlWidth = rect.width - LabelWidth;

            Rect Row(string labelKey)
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(rect.x, y, LabelWidth, 30f), labelKey.Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                Rect control = new Rect(rect.x + LabelWidth, y, controlWidth, 30f);
                y += RowHeight;
                return control;
            }

            if (Widgets.ButtonText(Row("PlanetCoverage"), stored.planetCoverage.ToStringPercent()))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (float coverage in PlanetCoverages)
                {
                    float local = coverage;
                    options.Add(new FloatMenuOption(local.ToStringPercent(), () => stored.planetCoverage = local));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            stored.rainfall = (OverallRainfall)Mathf.RoundToInt(Widgets.HorizontalSlider(Row("PlanetRainfall"), (float)stored.rainfall, 0f, OverallRainfallUtility.EnumValuesCount - 1,
                middleAlignment: true, "PlanetRainfall_Normal".Translate(), "PlanetRainfall_Low".Translate(), "PlanetRainfall_High".Translate(), 1f));

            stored.temperature = (OverallTemperature)Mathf.RoundToInt(Widgets.HorizontalSlider(Row("PlanetTemperature"), (float)stored.temperature, 0f, OverallTemperatureUtility.EnumValuesCount - 1,
                middleAlignment: true, "PlanetTemperature_Normal".Translate(), "PlanetTemperature_Low".Translate(), "PlanetTemperature_High".Translate(), 1f));

            stored.population = (OverallPopulation)Mathf.RoundToInt(Widgets.HorizontalSlider(Row("PlanetPopulation"), (float)stored.population, 0f, OverallPopulationUtility.EnumValuesCount - 1,
                middleAlignment: true, "PlanetPopulation_Normal".Translate(), "PlanetPopulation_Low".Translate(), "PlanetPopulation_High".Translate(), 1f));

            if (ModsConfig.OdysseyActive)
            {
                stored.landmarkDensity = (LandmarkDensity)Mathf.RoundToInt(Widgets.HorizontalSlider(Row("PlanetLandmarkDensity"), (float)stored.landmarkDensity, 0f, LandmarkDensityUtility.EnumValuesCount - 1,
                    middleAlignment: true, "PlanetLandmarkDensity_Normal".Translate(), "PlanetLandmarkDensity_Low".Translate(), "PlanetLandmarkDensity_High".Translate(), 1f));
            }

            if (ModsConfig.BiotechActive)
            {
                stored.pollution = Widgets.HorizontalSlider(Row("PlanetPollution"), stored.pollution, 0f, 1f,
                    middleAlignment: true, stored.pollution.ToStringPercent(), null, null, 0.05f);
            }

            if (Widgets.ButtonText(Row("MapSize"), "MapSizeDesc".Translate(stored.mapSize, stored.mapSize * stored.mapSize)))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (int size in Dialog_AdvancedGameConfig.MapSizes)
                {
                    int local = size;
                    options.Add(new FloatMenuOption("MapSizeDesc".Translate(local, local * local), () => stored.mapSize = local));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            if (Widgets.ButtonText(Row("MapStartSeason"), SeasonLabel(stored.startingSeason)))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (Season season in new[] { Season.Undefined, Season.Spring, Season.Summer, Season.Fall, Season.Winter })
                {
                    Season local = season;
                    options.Add(new FloatMenuOption(SeasonLabel(local), () => stored.startingSeason = local));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        private static string SeasonLabel(Season season)
        {
            return season == Season.Undefined ? "MapStartSeasonDefault".Translate().ToString() : season.LabelCap();
        }

        private static void DrawFactions(Rect rect, StoredWorldSettings stored)
        {
            int visible = stored.VisibleFactionCount;

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 26f), "NGP_WorldFactions".Translate(visible, StoredWorldSettings.MaxVisibleFactions));
            Text.Anchor = TextAnchor.UpperLeft;

            List<FactionDef> factions = FactionGenerator.ConfigurableFactions.ToList();
            Rect outRect = new Rect(rect.x, rect.y + 30f, rect.width, rect.height - 30f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, factions.Count * FactionRowHeight);
            Widgets.DrawMenuSection(outRect);
            outRect = outRect.ContractedBy(4f);
            viewRect.width = outRect.width - 16f;

            Widgets.BeginScrollView(outRect, ref factionScroll, viewRect);

            for (int i = 0; i < factions.Count; i++)
            {
                FactionDef faction = factions[i];
                Rect row = new Rect(0f, i * FactionRowHeight, viewRect.width, FactionRowHeight);
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                Texture2D icon = faction.FactionIcon;
                if (icon != null)
                {
                    GUI.color = faction.DefaultColor;
                    GUI.DrawTexture(new Rect(row.x + 4f, row.y + 3f, 24f, 24f), icon);
                    GUI.color = Color.white;
                }

                int count = stored.CountFor(faction);
                Rect plusRect = new Rect(row.xMax - 28f, row.y + 3f, 24f, 24f);
                Rect countRect = new Rect(plusRect.x - 34f, row.y, 30f, FactionRowHeight);
                Rect minusRect = new Rect(countRect.x - 28f, row.y + 3f, 24f, 24f);
                Rect labelRect = new Rect(row.x + 34f, row.y, minusRect.x - row.x - 40f, FactionRowHeight);

                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = count > 0 ? Color.white : Color.gray;
                Widgets.Label(labelRect, faction.LabelCap.Truncate(labelRect.width));
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(countRect, count.ToString());
                Text.Anchor = TextAnchor.UpperLeft;
                TooltipHandler.TipRegion(labelRect, faction.LabelCap + "\n\n" + faction.Description);

                if (Utils.DisableableButton(minusRect, "-", count > 0))
                {
                    stored.SetCount(faction, count - 1);
                }

                bool canAdd = count < faction.maxConfigurableAtWorldCreation
                    && (faction.hidden || visible < StoredWorldSettings.MaxVisibleFactions);
                if (Utils.DisableableButton(plusRect, "+", canAdd))
                {
                    stored.SetCount(faction, count + 1);
                }
            }

            Widgets.EndScrollView();
        }
    }
}
