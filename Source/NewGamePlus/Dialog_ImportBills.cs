using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class Dialog_ImportBills : Window
    {
        private enum RowKind
        {
            Section,
            ColonyHeader,
            BenchGroup,
            Record
        }

        private class Entry
        {
            public BillSource source;
            public BillRecord record;
            public string key;
            public bool importable;
            public bool alreadyHere;
            public string searchText;

            public bool Selectable => importable && !alreadyHere;
        }

        private class Row
        {
            public RowKind kind;
            public float height;
            public float indent;
            public string text;
            public ColonyBillCapture capture;
            public BillSource source;
            public List<Entry> entries;
            public Entry entry;
            public List<KeyValuePair<string, string>> detailLines;
            public float detailHeight;
        }

        private const float ButtonWidth = 120f;

        private readonly Building_WorkTable table;
        private readonly List<Building_WorkTable> otherBenches;
        private readonly QuickSearchWidget search = new QuickSearchWidget();

        private readonly HashSet<string> selectedKeys = new HashSet<string>();
        private readonly HashSet<ColonyBillCapture> expandedColonies = new HashSet<ColonyBillCapture>();
        private readonly HashSet<string> expandedGroups = new HashSet<string>();
        private readonly HashSet<BillRecord> expandedRecords = new HashSet<BillRecord>();
        private bool alsoOtherBenches;

        private Vector2 scrollPosition;

        private List<BillSource> sources;
        private readonly List<Entry> entries = new List<Entry>();
        private readonly Dictionary<BillSource, List<Entry>> entriesBySource = new Dictionary<BillSource, List<Entry>>();
        private readonly HashSet<string> importableKeys = new HashSet<string>();
        private readonly HashSet<string> importAllKeys = new HashSet<string>();

        private List<Row> rows;
        private readonly List<Entry> inScope = new List<Entry>();
        private float contentHeight;

        private int sourcesStamp = -1;
        private int sourcesBillCount = -1;
        private int sourcesVersion;
        private bool defaultsApplied;

        private int rowsVersion = -1;
        private int rowsExpandedVersion = -1;
        private float rowsViewWidth = -1f;
        private int expandedVersion;

        public override Vector2 InitialSize => new Vector2(700f, 720f);

        public Dialog_ImportBills(Building_WorkTable table)
        {
            this.table = table;
            otherBenches = BillPresets.SameTypeTargets(table);
            doCloseX = true;
            doCloseButton = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        private void EnsureSources()
        {
            PersistentData data = PersistentStore.Data;

            if (sources != null
                && data.billStamp == sourcesStamp
                && table.billStack.Count == sourcesBillCount)
            {
                return;
            }

            sourcesStamp = data.billStamp;
            sourcesBillCount = table.billStack.Count;
            sourcesVersion++;

            sources = BillPresets.SourcesFor(table);
            HashSet<string> onTable = BillPresets.KeysOnTable(table);

            entries.Clear();
            entriesBySource.Clear();
            importableKeys.Clear();
            importAllKeys.Clear();
            HashSet<BillRecord> live = new HashSet<BillRecord>();

            foreach (BillSource source in sources)
            {
                List<Entry> list = new List<Entry>();
                entriesBySource[source] = list;

                foreach (BillRecord record in source.records)
                {
                    Entry entry = new Entry
                    {
                        source = source,
                        record = record,
                        key = BillRecordKey.For(record),
                        importable = BillPresets.CanImport(record, table)
                    };
                    entry.alreadyHere = onTable.Contains(entry.key);
                    entry.searchText = record.Label + " " + (record.recipe.ProducedThingDef?.label ?? "");

                    if (entry.importable)
                    {
                        importableKeys.Add(entry.key);
                        if (!entry.alreadyHere)
                        {
                            importAllKeys.Add(entry.key);
                        }
                    }

                    entries.Add(entry);
                    list.Add(entry);
                    live.Add(record);
                }
            }

            selectedKeys.RemoveWhere(k => !importableKeys.Contains(k));
            expandedRecords.RemoveWhere(r => !live.Contains(r));
            expandedColonies.RemoveWhere(c => !sources.Any(s => s.capture == c));
            HashSet<string> groupKeys = new HashSet<string>(sources.Select(s => BillsUI.GroupKey(s.capture, s.group)));
            expandedGroups.RemoveWhere(k => !groupKeys.Contains(k));

            if (!defaultsApplied)
            {
                defaultsApplied = true;
                foreach (BillSource source in sources)
                {
                    if (source.capture != null)
                    {
                        expandedColonies.Add(source.capture);
                    }

                    if (source.originBench == table.def)
                    {
                        expandedGroups.Add(BillsUI.GroupKey(source.capture, source.group));
                    }
                }
            }

            expandedVersion++;
        }

        private void EnsureRows(float viewWidth)
        {
            if (rows != null
                && rowsVersion == sourcesVersion
                && rowsExpandedVersion == expandedVersion
                && rowsViewWidth == viewWidth)
            {
                return;
            }

            rowsVersion = sourcesVersion;
            rowsExpandedVersion = expandedVersion;
            rowsViewWidth = viewWidth;

            rows = BuildRows(viewWidth);

            contentHeight = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                contentHeight += rows[i].height;
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            EnsureSources();

            Rect titleRect = new Rect(inRect.x, inRect.y, inRect.width, 32f);
            using (new TextBlock(GameFont.Medium))
            {
                Widgets.Label(titleRect, "NGP_ImportDialogTitle".Translate());
            }

            Rect subtitleRect = new Rect(inRect.x, titleRect.yMax, inRect.width, 24f);
            GUI.color = Color.gray;
            Widgets.Label(subtitleRect, table.def.LabelCap);
            GUI.color = Color.white;

            bool searching = search.filter.Active;

            Rect controlRow = new Rect(inRect.x, subtitleRect.yMax + 4f, inRect.width, 26f);
            Rect selectAllRect = new Rect(controlRow.x, controlRow.y, ButtonWidth, controlRow.height);
            Rect selectNoneRect = new Rect(selectAllRect.xMax + 6f, controlRow.y, ButtonWidth, controlRow.height);
            Rect expandRect = new Rect(selectNoneRect.xMax + 6f, controlRow.y, ButtonWidth, controlRow.height);
            Rect searchRect = new Rect(expandRect.xMax + 10f, controlRow.y, controlRow.xMax - expandRect.xMax - 10f, controlRow.height);

            EnsureRows(inRect.width - 16f);

            bool anySelectable = inScope.Any(e => e.Selectable);
            if (Utils.DisableableButton(selectAllRect, "NGP_SelectAll".Translate(), anySelectable))
            {
                foreach (Entry entry in inScope)
                {
                    if (entry.Selectable)
                    {
                        selectedKeys.Add(entry.key);
                    }
                }
            }

            if (Utils.DisableableButton(selectNoneRect, "NGP_SelectNone".Translate(), selectedKeys.Count > 0))
            {
                selectedKeys.Clear();
            }

            bool anyExpanded = expandedColonies.Count > 0 || expandedGroups.Count > 0;
            if (Utils.DisableableButton(expandRect,
                    anyExpanded ? "NGP_CollapseAll".Translate() : "NGP_ExpandAll".Translate(),
                    !searching && sources.Count > 0))
            {
                if (anyExpanded)
                {
                    expandedColonies.Clear();
                    expandedGroups.Clear();
                }
                else
                {
                    foreach (BillSource source in sources)
                    {
                        if (source.capture != null)
                        {
                            expandedColonies.Add(source.capture);
                        }

                        expandedGroups.Add(BillsUI.GroupKey(source.capture, source.group));
                    }
                }

                expandedVersion++;
            }

            search.OnGUI(searchRect, delegate { expandedVersion++; });

            Rect footerRect = new Rect(inRect.x, inRect.yMax - Window.CloseButSize.y - 40f, inRect.width, 30f);
            float listBottom = footerRect.y - 6f;

            if (otherBenches.Count > 0)
            {
                Rect alsoRect = new Rect(inRect.x, footerRect.y - 30f, inRect.width, 24f);
                string benchLabel = Find.ActiveLanguageWorker.Pluralize(table.def.label, Gender.None, otherBenches.Count);
                Widgets.CheckboxLabeled(alsoRect, "NGP_AlsoOtherBenches".Translate(otherBenches.Count, benchLabel), ref alsoOtherBenches);
                listBottom = alsoRect.y - 6f;
            }

            Rect outRect = new Rect(inRect.x, controlRow.yMax + 6f, inRect.width, listBottom - controlRow.yMax - 6f);
            float viewWidth = outRect.width - 16f;
            EnsureRows(viewWidth);

            Rect viewRect = new Rect(0f, 0f, viewWidth, contentHeight);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            float y = 0f;
            int stripe = 0;
            foreach (Row row in rows)
            {
                Rect rowRect = new Rect(0f, y, viewWidth, row.height);
                switch (row.kind)
                {
                    case RowKind.Section:
                        float sectionY = y;
                        Widgets.ListSeparator(ref sectionY, viewWidth, row.text);
                        break;

                    case RowKind.Record:
                        DrawRecord(rowRect, row, stripe);
                        stripe++;
                        break;

                    default:
                        DrawHeader(rowRect, row, searching);
                        break;
                }

                y += row.height;
            }

            Widgets.EndScrollView();

            bool stackFull = table.billStack.Count >= BillStack.MaxCount;
            List<Building_WorkTable> alsoTo = alsoOtherBenches ? otherBenches : null;
            float buttonWidth = (footerRect.width - 10f) / 2f;
            Rect importSelectedRect = new Rect(footerRect.x, footerRect.y, buttonWidth, 30f);
            Rect importAllRect = new Rect(importSelectedRect.xMax + 10f, footerRect.y, buttonWidth, 30f);

            if (Utils.DisableableButton(importSelectedRect, "NGP_ImportSelected".Translate(selectedKeys.Count), selectedKeys.Count > 0 && !stackFull))
            {
                BillPresets.ImportMany(entries.Where(e => selectedKeys.Contains(e.key)).Select(e => e.record), table, alsoTo);
                Close();
            }

            if (Utils.DisableableButton(importAllRect, "NGP_ImportAllBills".Translate(importAllKeys.Count), importAllKeys.Count > 0 && !stackFull))
            {
                BillPresets.ImportMany(entries.Where(e => e.Selectable).Select(e => e.record), table, alsoTo);
                Close();
            }

            if (stackFull)
            {
                TooltipHandler.TipRegionByKey(footerRect, "NGP_BillStackFull");
            }
        }

        private List<Row> BuildRows(float viewWidth)
        {
            List<Row> rows = new List<Row>();
            inScope.Clear();
            bool searching = search.filter.Active;

            int before = rows.Count;
            foreach (BillSource source in sources.Where(s => s.isLibrary))
            {
                List<Entry> matched = Matched(source, searching);
                if (matched.Count > 0)
                {
                    AddGroup(rows, source, matched, 0f, searching, viewWidth);
                }
            }

            if (rows.Count > before)
            {
                rows.Insert(before, Section("NGP_BillLibrary"));
            }

            before = rows.Count;
            foreach (IGrouping<ColonyBillCapture, BillSource> colony in sources.Where(s => !s.isLibrary).GroupBy(s => s.capture))
            {
                Row header = new Row
                {
                    kind = RowKind.ColonyHeader,
                    height = BillsUI.GroupHeight,
                    capture = colony.Key,
                    entries = new List<Entry>()
                };
                int headerIndex = rows.Count;
                rows.Add(header);

                bool open = searching || expandedColonies.Contains(colony.Key);
                int benchCount = 0;
                foreach (BillSource source in colony)
                {
                    List<Entry> matched = Matched(source, searching);
                    if (matched.Count == 0)
                    {
                        continue;
                    }

                    benchCount++;
                    header.entries.AddRange(matched);
                    if (open)
                    {
                        AddGroup(rows, source, matched, 16f, searching, viewWidth);
                    }
                    else
                    {
                        inScope.AddRange(matched);
                    }
                }

                if (header.entries.Count == 0)
                {
                    rows.RemoveAt(headerIndex);
                    continue;
                }

                header.text = "NGP_ColonyRow".Translate(colony.Key.Label, benchCount, header.entries.Count);
            }

            if (rows.Count > before)
            {
                rows.Insert(before, Section("NGP_BillColonies"));
            }

            return rows;
        }

        private static Row Section(string key)
        {
            return new Row { kind = RowKind.Section, height = BillsUI.SectionHeight, text = key.Translate() };
        }

        private List<Entry> Matched(BillSource source, bool searching)
        {
            List<Entry> all = entriesBySource[source];
            return searching ? all.Where(e => search.filter.Matches(e.searchText)).ToList() : all;
        }

        private void AddGroup(List<Row> rows, BillSource source, List<Entry> matched, float indent, bool searching, float viewWidth)
        {
            rows.Add(new Row
            {
                kind = RowKind.BenchGroup,
                height = BillsUI.GroupHeight,
                indent = indent,
                source = source,
                entries = matched,
                text = "NGP_BenchGroupRow".Translate(
                    source.originBench != null ? source.originBench.LabelCap : (TaggedString)"?", matched.Count)
            });

            inScope.AddRange(matched);

            if (!searching && !expandedGroups.Contains(BillsUI.GroupKey(source.capture, source.group)))
            {
                return;
            }

            foreach (Entry entry in matched)
            {
                Row row = new Row
                {
                    kind = RowKind.Record,
                    height = BillsUI.RowHeight,
                    indent = indent,
                    entry = entry
                };

                if (expandedRecords.Contains(entry.record))
                {
                    row.detailLines = BillDetails.Lines(entry.record, source.originBench,
                        source.isLibrary ? null : source.capture.Label);
                    row.detailHeight = BillDetails.Height(row.detailLines, viewWidth - 64f);
                    row.height += row.detailHeight + BillsUI.DetailGap;
                }

                rows.Add(row);
            }
        }

        private MultiCheckboxState StateOf(List<Entry> list, out int selectable)
        {
            selectable = 0;
            int on = 0;
            foreach (Entry entry in list)
            {
                if (!entry.Selectable)
                {
                    continue;
                }

                selectable++;
                if (selectedKeys.Contains(entry.key))
                {
                    on++;
                }
            }

            if (on == 0)
            {
                return MultiCheckboxState.Off;
            }

            return on == selectable ? MultiCheckboxState.On : MultiCheckboxState.Partial;
        }

        private void DrawHeaderCheckbox(Rect rect, List<Entry> list)
        {
            MultiCheckboxState state = StateOf(list, out int selectable);
            if (selectable == 0)
            {
                bool off = false;
                Widgets.Checkbox(rect.position, ref off, BillsUI.IconSize, disabled: true);
                return;
            }

            MultiCheckboxState next = Widgets.CheckboxMulti(rect, state);
            if (next == state)
            {
                return;
            }

            foreach (Entry entry in list)
            {
                if (!entry.Selectable)
                {
                    continue;
                }

                if (next == MultiCheckboxState.On)
                {
                    selectedKeys.Add(entry.key);
                }
                else
                {
                    selectedKeys.Remove(entry.key);
                }
            }
        }

        private void DrawHeader(Rect rect, Row row, bool searching)
        {
            bool isColony = row.kind == RowKind.ColonyHeader;
            if (isColony)
            {
                Widgets.DrawLightHighlight(rect);
            }

            Widgets.DrawHighlightIfMouseover(rect);

            float x = rect.x + row.indent + 2f;
            DrawHeaderCheckbox(new Rect(x, rect.y + 2f, BillsUI.IconSize, BillsUI.IconSize), row.entries);

            Rect expandRect = new Rect(x + BillsUI.Stride, rect.y + 2f, BillsUI.IconSize, BillsUI.IconSize);
            bool expanded = isColony
                ? expandedColonies.Contains(row.capture)
                : expandedGroups.Contains(BillsUI.GroupKey(row.source.capture, row.source.group));

            if (!searching && BillsUI.Expander(expandRect, expanded))
            {
                ToggleHeader(row, expanded);
            }

            Rect labelRect = new Rect(expandRect.xMax + 6f, rect.y, rect.xMax - expandRect.xMax - 10f, rect.height);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.LabelEllipses(labelRect, row.text);
            Text.Anchor = TextAnchor.UpperLeft;

            if (!searching && Widgets.ButtonInvisible(labelRect))
            {
                ToggleHeader(row, expanded);
            }
        }

        private void ToggleHeader(Row row, bool expanded)
        {
            if (row.kind == RowKind.ColonyHeader)
            {
                if (expanded)
                {
                    expandedColonies.Remove(row.capture);
                }
                else
                {
                    expandedColonies.Add(row.capture);
                }
            }
            else
            {
                string key = BillsUI.GroupKey(row.source.capture, row.source.group);
                if (expanded)
                {
                    expandedGroups.Remove(key);
                }
                else
                {
                    expandedGroups.Add(key);
                }
            }

            expandedVersion++;
        }

        private void ToggleRecord(BillRecord record, bool expanded)
        {
            if (expanded)
            {
                expandedRecords.Remove(record);
            }
            else
            {
                expandedRecords.Add(record);
            }

            expandedVersion++;
        }

        private void DrawRecord(Rect rect, Row row, int stripe)
        {
            Entry entry = row.entry;
            BillRecord record = entry.record;
            Rect headerRect = new Rect(rect.x, rect.y, rect.width, BillsUI.RowHeight);

            if (stripe % 2 == 1)
            {
                Widgets.DrawLightHighlight(headerRect);
            }

            Widgets.DrawHighlightIfMouseover(headerRect);

            float x = headerRect.x + row.indent + 4f;
            bool isSelected = selectedKeys.Contains(entry.key);
            bool checkOn = isSelected;
            Widgets.Checkbox(new Vector2(x, headerRect.y + 4f), ref checkOn, BillsUI.IconSize, disabled: !entry.importable);
            if (checkOn != isSelected)
            {
                if (checkOn)
                {
                    selectedKeys.Add(entry.key);
                }
                else
                {
                    selectedKeys.Remove(entry.key);
                }
            }

            Rect iconRect = new Rect(x + BillsUI.Stride, headerRect.y + 4f, BillsUI.IconSize, BillsUI.IconSize);
            BillsUI.RecipeIcon(iconRect, record);

            float buttonX = headerRect.xMax;
            Rect deleteRect = new Rect(buttonX - 27f, headerRect.y + 4f, BillsUI.IconSize, BillsUI.IconSize);
            buttonX -= BillsUI.Stride;
            Rect renameRect = new Rect(buttonX - 27f, headerRect.y + 4f, BillsUI.IconSize, BillsUI.IconSize);
            buttonX -= BillsUI.Stride;
            Rect expandRect = new Rect(buttonX - 27f, headerRect.y + 4f, BillsUI.IconSize, BillsUI.IconSize);
            buttonX -= BillsUI.Stride;
            Rect repeatRect = new Rect(buttonX - 74f, headerRect.y, 70f, headerRect.height);
            Rect labelRect = new Rect(iconRect.xMax + 6f, headerRect.y, repeatRect.x - iconRect.xMax - 10f, headerRect.height);

            string label = record.Label;
            if (!entry.importable)
            {
                GUI.color = Color.gray;
                label += " (" + "NGP_ResearchLocked".Translate() + ")";
            }
            else if (entry.alreadyHere)
            {
                GUI.color = Color.gray;
                label += " (" + "NGP_AlreadyHere".Translate() + ")";
            }

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.LabelEllipses(labelRect, label);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(repeatRect, BillDetails.RepeatShort(record));
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;

            bool isExpanded = expandedRecords.Contains(record);
            if (Widgets.ButtonInvisible(labelRect))
            {
                ToggleRecord(record, isExpanded);
            }

            if (BillsUI.Expander(expandRect, isExpanded, "NGP_ExpandDetailsTip"))
            {
                ToggleRecord(record, isExpanded);
            }

            if (Widgets.ButtonImage(renameRect, TexButton.Rename, Color.white, doMouseoverSound: true,
                    tooltip: "NGP_RenameBillTip".Translate().ToString()))
            {
                BillRecord toRename = record;
                Find.WindowStack.Add(new Dialog_RenameStored<BillRecord>(toRename,
                    delegate { toRename.labelPinned = !toRename.customName.NullOrEmpty(); }));
            }

            if (Widgets.ButtonImage(deleteRect, TexButton.Delete, Color.white, doMouseoverSound: true,
                    tooltip: "NGP_DeleteBillTip".Translate().ToString()))
            {
                BillRecord toDelete = record;
                BillSource source = entry.source;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "NGP_ConfirmDeleteBill".Translate(toDelete.Label),
                    delegate { BillPresets.DeleteRecord(toDelete, source.group, source.capture); },
                    destructive: true));
            }

            if (row.detailLines != null)
            {
                Rect detailRect = new Rect(rect.x + 60f, headerRect.yMax, rect.width - 64f, row.detailHeight);
                Widgets.DrawBoxSolid(detailRect, new Color(1f, 1f, 1f, 0.05f));
                BillDetails.Draw(detailRect, row.detailLines);
            }
        }
    }
}
