using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class FarmingTabUI
    {
        private const float RowHeight = 34f;
        private const float HeaderHeight = 30f;
        private const float LabelWidth = 260f;
        private const float DropdownWidth = 260f;
        private const float NumberWidth = 78f;
        private const float CheckWidth = 78f;

        private static readonly string[] LimitKeys =
        {
            "NGP_SlaughterTotal", "NGP_SlaughterMales", "NGP_SlaughterYoungMales", "NGP_SlaughterFemales", "NGP_SlaughterYoungFemales"
        };

        private static Vector2 scrollPosition;
        private static float contentHeight;

        public static void Draw(Rect rect)
        {
            StoredFarming farming = PersistentStore.Profile.farming;

            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(contentHeight, rect.height));
            Widgets.BeginScrollView(rect, ref scrollPosition, viewRect);

            float y = PawnsTabUI.DrawDescription(viewRect.width, 0f, "NGP_FarmingTabDesc");
            y = DrawGrowingZones(farming, viewRect.width, y + 4f);
            y = DrawGrowers(farming, viewRect.width, y + 10f);
            y = DrawSlaughter(farming, viewRect.width, y + 10f);

            contentHeight = y + 12f;
            Widgets.EndScrollView();
        }

        private static float DrawHeader(float width, float y, string key, string tipKey)
        {
            Rect rect = new Rect(0f, y, width, HeaderHeight);
            Text.Anchor = TextAnchor.LowerLeft;
            Widgets.Label(new Rect(4f, y, width, HeaderHeight - 4f), key.Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawLineHorizontal(0f, rect.yMax - 2f, width);
            GUI.color = Color.white;
            TooltipHandler.TipRegionByKey(rect, tipKey);
            return rect.yMax + 2f;
        }

        private static void RowLabel(float y, string label)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(8f, y, LabelWidth - 8f, RowHeight), label);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static string PlantLabel(ThingDef plant)
        {
            return plant == null ? "NGP_Untouched".Translate().ToString() : plant.LabelCap.ToString();
        }

        private static float DrawGrowingZones(StoredFarming farming, float width, float y)
        {
            y = DrawHeader(width, y, "NGP_GrowingZones", "NGP_GrowingZonesTip");

            RowLabel(y, "NGP_GrowingZonePlant".Translate());
            Rect plantRect = new Rect(LabelWidth, y + 2f, DropdownWidth, RowHeight - 4f);
            if (Widgets.ButtonText(plantRect, PlantLabel(farming.zonePlant)))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>
                {
                    new FloatMenuOption(PlantLabel(null), () => farming.zonePlant = null)
                };

                foreach (ThingDef plant in DefDatabase<ThingDef>.AllDefsListForReading.Where(ZoneDefaults.CanGrowInZones).OrderBy(p => p.label))
                {
                    ThingDef local = plant;
                    options.Add(new FloatMenuOption(local.LabelCap, () => farming.zonePlant = local, local));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            y += RowHeight;

            Rect sowRect = new Rect(8f, y, LabelWidth + DropdownWidth - 8f, RowHeight - 6f);
            Widgets.CheckboxLabeled(sowRect, "NGP_GrowingZoneAllowSow".Translate(), ref farming.zoneAllowSow);
            y += RowHeight - 4f;

            Rect cutRect = new Rect(8f, y, LabelWidth + DropdownWidth - 8f, RowHeight - 6f);
            Widgets.CheckboxLabeled(cutRect, "NGP_GrowingZoneAllowCut".Translate(), ref farming.zoneAllowCut);
            return y + RowHeight - 4f;
        }

        private static float DrawGrowers(StoredFarming farming, float width, float y)
        {
            y = DrawHeader(width, y, "NGP_GrowerBuildings", "NGP_GrowerBuildingsTip");

            List<ThingDef> buildings = GrowerDefaults.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                ThingDef building = buildings[i];
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(new Rect(0f, y, width, RowHeight));
                }

                Widgets.ThingIcon(new Rect(4f, y + 3f, RowHeight - 6f, RowHeight - 6f), building);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(RowHeight + 6f, y, LabelWidth - RowHeight - 6f, RowHeight), building.LabelCap.Truncate(LabelWidth - RowHeight - 10f));
                Text.Anchor = TextAnchor.UpperLeft;

                ThingDef stored = farming.PlantFor(building);
                ThingDef untouched = GrowerDefaults.Untouched(building);
                string untouchedLabel = untouched != null
                    ? "NGP_UntouchedValue".Translate(untouched.LabelCap).ToString()
                    : "NGP_Untouched".Translate().ToString();

                Rect plantRect = new Rect(LabelWidth, y + 2f, DropdownWidth, RowHeight - 4f);
                GUI.color = stored != null ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                bool clicked = Widgets.ButtonText(plantRect, (stored != null ? stored.LabelCap.ToString() : untouchedLabel).Truncate(DropdownWidth - 12f));
                GUI.color = Color.white;

                if (clicked)
                {
                    List<FloatMenuOption> options = new List<FloatMenuOption>
                    {
                        new FloatMenuOption(untouchedLabel, () => SetGrowerPlant(farming, building, null))
                    };

                    foreach (ThingDef plant in GrowerDefaults.PlantsFor(building))
                    {
                        ThingDef local = plant;
                        options.Add(new FloatMenuOption(local.LabelCap, () => SetGrowerPlant(farming, building, local), local));
                    }

                    Find.WindowStack.Add(new FloatMenu(options));
                }

                y += RowHeight;
            }

            if (buildings.Count == 0)
            {
                GUI.color = Color.gray;
                RowLabel(y, "NGP_NoGrowerBuildings".Translate());
                GUI.color = Color.white;
                y += RowHeight;
            }

            return y;
        }

        private static void SetGrowerPlant(StoredFarming farming, ThingDef building, ThingDef plant)
        {
            farming.SetPlant(building, plant);
            GrowerDefaults.Refresh();
        }

        private static float DrawSlaughter(StoredFarming farming, float width, float y)
        {
            y = DrawHeader(width, y, "NGP_AutoSlaughter", "NGP_AutoSlaughterTip");

            float numbersX = width - 28f - 2f * CheckWidth - LimitKeys.Length * NumberWidth;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.gray;
            for (int i = 0; i < LimitKeys.Length; i++)
            {
                Widgets.Label(new Rect(numbersX + i * NumberWidth, y, NumberWidth, 30f), LimitKeys[i].Translate());
            }

            float checksX = numbersX + LimitKeys.Length * NumberWidth;
            Widgets.Label(new Rect(checksX, y, CheckWidth, 30f), "NGP_SlaughterPregnant".Translate());
            Widgets.Label(new Rect(checksX + CheckWidth, y, CheckWidth, 30f), "NGP_SlaughterBonded".Translate());
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            y += 32f;

            AutoSlaughterConfig toRemove = null;
            for (int i = 0; i < farming.slaughter.Count; i++)
            {
                AutoSlaughterConfig config = farming.slaughter[i];
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(new Rect(0f, y, width, RowHeight));
                }

                Widgets.ThingIcon(new Rect(4f, y + 3f, RowHeight - 6f, RowHeight - 6f), config.animal);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(RowHeight + 6f, y, numbersX - RowHeight - 10f, RowHeight), config.animal.LabelCap.Truncate(numbersX - RowHeight - 14f));
                Text.Anchor = TextAnchor.UpperLeft;

                LimitField(new Rect(numbersX, y, NumberWidth, RowHeight), ref config.maxTotal, ref config.uiMaxTotalBuffer);
                LimitField(new Rect(numbersX + NumberWidth, y, NumberWidth, RowHeight), ref config.maxMales, ref config.uiMaxMalesBuffer);
                LimitField(new Rect(numbersX + 2f * NumberWidth, y, NumberWidth, RowHeight), ref config.maxMalesYoung, ref config.uiMaxMalesYoungBuffer);
                LimitField(new Rect(numbersX + 3f * NumberWidth, y, NumberWidth, RowHeight), ref config.maxFemales, ref config.uiMaxFemalesBuffer);
                LimitField(new Rect(numbersX + 4f * NumberWidth, y, NumberWidth, RowHeight), ref config.maxFemalesYoung, ref config.uiMaxFemalesYoungBuffer);

                Widgets.Checkbox(checksX + (CheckWidth - 24f) / 2f, y + (RowHeight - 24f) / 2f, ref config.allowSlaughterPregnant);
                Widgets.Checkbox(checksX + CheckWidth + (CheckWidth - 24f) / 2f, y + (RowHeight - 24f) / 2f, ref config.allowSlaughterBonded);

                Rect deleteRect = new Rect(width - 26f, y + (RowHeight - 24f) / 2f, 24f, 24f);
                TooltipHandler.TipRegionByKey(deleteRect, "NGP_RemoveSlaughterTip");
                if (Widgets.ButtonImage(deleteRect, TexButton.Delete))
                {
                    toRemove = config;
                }

                y += RowHeight;
            }

            if (toRemove != null)
            {
                farming.slaughter.Remove(toRemove);
            }

            if (farming.slaughter.Count == 0)
            {
                GUI.color = Color.gray;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(8f, y, width - 8f, RowHeight), "NGP_NoStoredSlaughter".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                y += RowHeight;
            }

            y += 6f;
            float buttonWidth = (width - 20f) / 3f;
            Rect addRect = new Rect(0f, y, buttonWidth, 30f);
            Rect captureRect = new Rect(addRect.xMax + 10f, y, buttonWidth, 30f);
            Rect resetRect = new Rect(width - buttonWidth, y, buttonWidth, 30f);

            if (Widgets.ButtonText(addRect, "NGP_AddSlaughterAnimal".Translate()))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (ThingDef animal in AutoSlaughterDefaults.Animals())
                {
                    if (farming.SlaughterFor(animal) != null)
                    {
                        continue;
                    }

                    ThingDef local = animal;
                    options.Add(new FloatMenuOption(local.LabelCap, () => farming.slaughter.Add(new AutoSlaughterConfig { animal = local }), local));
                }

                if (options.Count == 0)
                {
                    options.Add(new FloatMenuOption("NGP_NoSlaughterAnimalLeft".Translate(), null));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            Map map = Current.ProgramState == ProgramState.Playing ? Find.CurrentMap : null;
            TooltipHandler.TipRegionByKey(captureRect, map != null ? "NGP_CaptureSlaughterTip" : "NGP_NeedRunningGame");
            if (Utils.DisableableButton(captureRect, "NGP_CaptureSlaughter".Translate(), map != null))
            {
                int captured = AutoSlaughterDefaults.CaptureFrom(map);
                PersistentStore.Save();
                Messages.Message("NGP_CapturedSlaughter".Translate(captured), MessageTypeDefOf.NeutralEvent, historical: false);
            }

            if (Utils.DisableableButton(resetRect, "NGP_ResetToVanilla".Translate(), farming.slaughter.Count > 0))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("NGP_ConfirmResetSlaughter".Translate(), delegate
                {
                    farming.slaughter.Clear();
                    PersistentStore.Save();
                }));
            }

            return y + 30f;
        }

        // An empty field means no limit.
        private static void LimitField(Rect cell, ref int value, ref string buffer)
        {
            Rect field = new Rect(cell.x + 6f, cell.y + 4f, cell.width - 12f, cell.height - 8f);
            if (buffer == null)
            {
                buffer = value == AutoSlaughterConfig.NoLimit ? "" : value.ToString();
            }

            string typed = Widgets.TextField(field, buffer);
            if (typed == buffer)
            {
                return;
            }

            if (typed.Length == 0)
            {
                buffer = typed;
                value = AutoSlaughterConfig.NoLimit;
            }
            else if (typed.Length <= 4 && int.TryParse(typed, out int parsed) && parsed >= 0)
            {
                buffer = typed;
                value = parsed;
            }
        }
    }
}
