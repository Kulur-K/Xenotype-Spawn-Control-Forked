// Copyright (c) 2022 bradson
// This Source Code Form is subject to the terms of the MIT license.
// If a copy of the license was not distributed with this file,
// You can obtain one at https://opensource.org/licenses/MIT/.

using System.Globalization;
using System.IO;
using System.Linq;
using XenotypeSpawnControl.GUIExtensions;
// ReSharper disable StringCompareToIsCultureSpecific

namespace XenotypeSpawnControl;

public static class ModSettingsWindow
{
	public static readonly Tab[] Tabs =
	[
		new Tab<FactionDef>
		{
			Title = Strings.Translated.Factions,
			Defs = DefDatabase<FactionDef>.AllDefsListForReading.Where(static faction => faction.humanlikeFaction)
		},
		new Tab<MemeDef>
		{
			RequirementsMet = ModsConfig.IdeologyActive,
			Title = Strings.Translated.Memes,
			Defs = DefDatabase<MemeDef>.AllDefsListForReading
		},
		new Tab<PawnKindDef>
		{
			Title = Strings.Translated.PawnKinds,
			Defs = DefDatabase<PawnKindDef>.AllDefsListForReading.Where(static p => p.RaceProps is { Humanlike: true })
		},
		new ExistingXenotypesTab
		{
			Title = Strings.Translated.ExistingXenotypes
		},
		new EditorTab
		{
			Title = Strings.Translated.Editor
		}
	];

	public static void DoWindowContents(Rect inRect)
	{
		if (Event.current.type == EventType.Layout)
			return;
		
		// FORKED: reset all only resets spawn chances, so it is only shown on the chance tabs
		var windowRect = Find.WindowStack.currentlyDrawnWindow.windowRect;
		if (_currentTab is not (EditorTab or ExistingXenotypesTab) && Widgets.ButtonText(
			new(windowRect.width - Window.CloseButSize.x - (Window.StandardMargin * 2f),
				windowRect.height - Window.FooterRowHeight - Window.StandardMargin, Window.CloseButSize.x,
				Window.CloseButSize.y),
			Strings.Translated.ResetAll))
		{
			Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(Strings.Translated.ConfirmReset,
				XenotypeChanceDatabases.ResetAll, destructive: true));
		}

		// FORKED: room for the group captions above the tabs
		inRect.yMin += 30f + TabGroupCaptionHeight;

		Widgets.DrawMenuSection(inRect);
		DrawTabGroups(inRect);

		inRect = inRect.ContractedBy(20f);

		inRect.width -= 200f;

		/*var titleListing = new Listing_Standard();
		titleListing.Begin(inRect);

		// searchText = titleListing.TextEntry(searchText);
		titleListing.End();*/

		inRect.width += 200f;
		// inRect.yMin += 60f;
		
		try
		{
			_currentTab.DoWindowContents(inRect);
		}
		catch (Exception ex)
		{
			Log.Error($"{ex}");
		}
	}

	static ModSettingsWindow()
	{
		var tabs = Tabs;
		for (var i = 0; i < tabs.Length; i++)
		{
			var tab = tabs[i];
			if (tab.RequirementsMet)
				(tab is EditorTab or ExistingXenotypesTab ? _editTabList : _chanceTabList)
					.Add(new(tab, static () => ref _currentTab));
		}
	}

	private const float TabGroupCaptionHeight = 20f;
	private const float TabGroupGap = 24f;
	private const float TabHeight = 32f;

	/// <summary>FORKED: spawn chance tabs and xenotype editing tabs as two groups, with a gap and a caption each</summary>
	private static void DrawTabGroups(Rect rect)
	{
		var tabCount = _chanceTabList.Count + _editTabList.Count;
		var tabWidth = Mathf.Min(200f, (rect.width - TabGroupGap) / tabCount);

		var chanceWidth = tabWidth * _chanceTabList.Count;
		DrawTabGroup(new(rect.x, rect.y, chanceWidth, rect.height), _chanceTabList, tabWidth,
			Strings.Translated.TabGroupChances);

		var editX = rect.x + chanceWidth + TabGroupGap;
		DrawTabGroup(new(editX, rect.y, tabWidth * _editTabList.Count, rect.height), _editTabList, tabWidth,
			Strings.Translated.TabGroupEditing);
	}

	private static void DrawTabGroup(Rect rect, List<TabRecord> tabs, float tabWidth, string caption)
	{
		if (tabs.Count == 0)
			return;

		TabDrawer.DrawTabs(rect, tabs, tabWidth);

		var captionRect = new Rect(rect.x + 4f, rect.y - TabHeight - TabGroupCaptionHeight, rect.width - 8f,
			TabGroupCaptionHeight);
		var font = Text.Font;
		var anchor = Text.Anchor;
		var color = GUI.color;
		Text.Font = GameFont.Tiny;
		Text.Anchor = TextAnchor.LowerLeft;
		GUI.color = XenotypeGroups.HeaderColor;
		Widgets.Label(new(captionRect.x, captionRect.y, captionRect.width, captionRect.height - 3f), caption);
		GUI.color = XenotypeGroups.LineColor;
		Widgets.DrawLineHorizontal(captionRect.x, captionRect.yMax - 2f, captionRect.width);
		GUI.color = color;
		Text.Anchor = anchor;
		Text.Font = font;
	}

	/// <summary>FORKED: search box shared by the xenotype tabs, so both look the same</summary>
	private static Rect DrawSearchBox(ref Rect inRect, ref string searchText)
	{
		var searchLabelWidth = Text.CalcSize(Strings.Translated.Search).x + 8f;
		Widgets.Label(new Rect(inRect.x, inRect.y + 4f, searchLabelWidth, 24f), Strings.Translated.Search);
		var fieldRect = new Rect(inRect.x + searchLabelWidth, inRect.y, 300f, 30f);
		searchText = Widgets.TextField(fieldRect, searchText);
		inRect.yMin += 36f;
		return fieldRect;
	}

	private static bool MatchesSearch(string searchText, string? a, string? b = null)
		=> searchText.Length == 0
			|| (a ?? "").IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0
			|| (b ?? "").IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;

	public abstract class Tab
	{
		public string Title { get; init; }
		
		public bool RequirementsMet { get; init; } = true;
		
		public abstract void DoWindowContents(Rect inRect);

		protected Tab() => Title ??= GetType().Name;
	}

	public class Tab<T> : Tab where T : Def
	{
		public IEnumerable<T> Defs { get; init; } = DefDatabase<T>.AllDefs;

		public IEnumerable<ModifiableXenotype> Xenotypes { get; set; }
			= ModifiableXenotypeDatabase.AllValues.Values;

		public Listing_Standard Listing { get; } = new() { verticalSpacing = 4f };

		private string? _currentlySelectedDefName;
		private readonly ScrollViewStatus _defScrollViewStatus = new();
		private readonly ScrollViewStatus _xenotypeScrollViewStatus = new();

		public override void DoWindowContents(Rect inRect)
		{
			var leftHalfRect = inRect.LeftHalf();
			var rightHalfRect = inRect.RightHalf();
			leftHalfRect.width -= 20f;
			ListDefs(leftHalfRect);
			ListXenotypes(rightHalfRect);
		}

		public void ListDefs(Rect outRect)
		{
			using var listingScope
				= new ScrollableListingScope(outRect, _defScrollViewStatus, Listing);
			
			var listing = listingScope.Listing;

			// FORKED: grouped by vanilla and each mod, like the xenotype lists
			_groupedDefs ??= BuildGroupedDefs();

			string? currentGroup = null;
			foreach (var (label, defName, group) in _groupedDefs)
			{
				if (group != currentGroup)
				{
					currentGroup = group;
					XenotypeGroups.DrawHeader(listing, group);
				}

				if (listing.SelectionButton(label, _currentlySelectedDefName == defName))
					_currentlySelectedDefName = defName;
			}

			if (typeof(T) != typeof(FactionDef))
				return;

			listing.Gap(8f);

			if (listing.SelectionButton(Strings.Translated.NoFaction,
				_currentlySelectedDefName == Strings.NoFactionKey))
			{
				_currentlySelectedDefName = Strings.NoFactionKey;
			}
		}

		private List<(string Label, string DefName, string Group)>? _groupedDefs;

		private List<(string Label, string DefName, string Group)> BuildGroupedDefs()
		{
			var defs = Defs.Select(static def => (def.LabelCap.Resolve(), def.defName)).ToList();
			ReplaceEmptyLabels(defs);

			var groups = Defs.ToDictionary(static def => def.defName, static def => XenotypeGroups.GroupOf(def));

			defs.Sort((a, b)
				=> XenotypeGroups.Compare(groups[a.defName], groups[b.defName]) is var groupResult && groupResult != 0
					? groupResult
					: string.CompareOrdinal(a.Item1, b.Item1) is var labelResult && labelResult != 0
						? labelResult
						: string.CompareOrdinal(a.defName, b.defName));

			var result = new List<(string, string, string)>(defs.Count);
			foreach (var (defLabel, defName) in defs)
			{
				var label = defLabel;
				if (!defName.EqualsIgnoreCase(label)
					&& defs.Exists(otherDef => otherDef.Item1.EqualsIgnoreCase(label) && otherDef.defName != defName))
				{
					label += $" ({defName})";
				}

				result.Add((label, defName, XenotypeGroups.HeaderFor(groups[defName])!));
			}

			return result;
		}

		private static void ReplaceEmptyLabels(List<(string label, string defName)> defs)
		{
			for (var i = 0; i < defs.Count; i++)
			{
				var def = defs[i];
				ref var label = ref def.label;
				if (!string.IsNullOrWhiteSpace(label))
					continue;

				label = def.defName;
				defs[i] = def;
			}
		}

		public void ListXenotypes(Rect outRect)
		{
			if (_currentlySelectedDefName is null)
				return;

			var xenotypeChances = XenotypeChanceDatabase<T>.For(_currentlySelectedDefName);

			// FORKED: options stay visible below the scrolling list
			const float footerHeight = (FOOTER_ROW_HEIGHT * 3f) + 18f;
			var footerRect = outRect with { yMin = outRect.yMax - footerHeight, width = outRect.width - 20f };
			outRect.yMax -= footerHeight;
			DrawFooter(footerRect, xenotypeChances);

			using var listingScope
				= new ScrollableListingScope(outRect, _xenotypeScrollViewStatus, new() { verticalSpacing = 4f });
			
			var listing = listingScope.Listing;


			// first show all INACTIVE xenotypes
			foreach (var unloadedXenotypeKeyValuePair in xenotypeChances.UnloadedXenotypes.OrderBy(static unloaded
				=> unloaded.Key))
			{
				InactiveLabel(listing, unloadedXenotypeKeyValuePair);
			}

			// FORKED: custom xenotypes hidden in the custom xenotype tab are left out, unless they have a chance
			var allowedXenotypes = xenotypeChances.AllAllowedXenotypeChances
				.Where(static xenotypeChance => xenotypeChance.RawValue > 0
					|| xenotypeChance.Xenotype is not { CustomXenotype: not null } custom
					|| custom is ModifiableXenotype.Generated
					|| !CustomXenotypeVisibility.IsHidden(custom.Name))
				.Select(static xenotypeChance => (xenotypeChance.Xenotype, xenotypeChance)).ToList();

			// FORKED: sort into groups: generated and baseliner first, then vanilla, each mod, and custom xenotypes
			allowedXenotypes.Sort(static (aKey, bKey) =>
			{
				var a = aKey.Xenotype;
				var b = bKey.Xenotype;

				var groupResult = XenotypeGroups.Compare(a, b);
				if (groupResult != 0)
					return groupResult;

				var bIsBaseliner = b.Def == XenotypeDefOf.Baseliner;

				return a.Def == XenotypeDefOf.Baseliner
					? bIsBaseliner ? CompareLabelsAndNames(a, b) : -1
					: bIsBaseliner
						? 1
						: a is ModifiableXenotype.Generated == b is ModifiableXenotype.Generated
							? a is ModifiableXenotype.Random != b is ModifiableXenotype.Random
								? a is ModifiableXenotype.Random ? -1 : 1
								: CompareLabelsAndNames(a, b)
							: a is ModifiableXenotype.Generated
								? -1
								: 1;
			});

			// then show all configurable xenotypes
			string? currentGroup = null;
			foreach (var (xenotype, xenotypeChance) in allowedXenotypes)
			{
				var group = XenotypeGroups.HeaderFor(xenotype);
				if (group != currentGroup)
				{
					currentGroup = group;
					if (group != null)
						XenotypeGroups.DrawHeader(listing, group);
				}

				var label = xenotype.DisplayLabel;

				listing.XenotypeChanceDisplay(xenotypeChances, xenotypeChance, (label != xenotype.Name
						|| (xenotype.Def?.LabelCap.Resolve() is [_, ..] defLabel && !defLabel.EqualsIgnoreCase(label)))
					&& allowedXenotypes.Exists(other
						=> other.xenotypeChance != xenotypeChance
						&& other.Xenotype.DisplayLabel.EqualsIgnoreCase(label)));
			}

		}

		private static int CompareLabelsAndNames(ModifiableXenotype a, ModifiableXenotype b)
			=> string.CompareOrdinal(a.DisplayLabel, b.DisplayLabel) is var labelResult && labelResult != 0
				? labelResult
				: string.CompareOrdinal(a.Name, b.Name) is var nameResult && nameResult != 0
					? nameResult
					: string.CompareOrdinal(a.Def?.label, b.Def?.label);

		private string? _selectedTemplate = XenotypeChanceDatabases.Templates.Keys.FirstOrDefault();
		
		/// <summary>FORKED: one labeled row in the footer: template picker, apply, and save/manage</summary>
		private void DrawTemplateRow(Rect row, XenotypeChances<T> xenotypeChances)
		{
			const float gap = 6f;

			var templates = XenotypeChanceDatabases.Templates;
			if (_selectedTemplate is null || !templates.ContainsKey(_selectedTemplate))
				_selectedTemplate = templates.Keys.FirstOrDefault();

			var label = Strings.Translated.Templates + ":";
			var labelWidth = Text.CalcSize(label).x + gap;
			var manageWidth = Math.Max(100f, Text.CalcSize(Strings.Translated.TemplateManage).x + 20f);
			var applyWidth = Math.Max(70f, Text.CalcSize(Strings.Translated.Apply).x + 20f);

			var anchor = Text.Anchor;
			Text.Anchor = TextAnchor.MiddleLeft;
			Widgets.Label(new(row.x, row.y, labelWidth, row.height), label);
			Text.Anchor = anchor;

			var manageRect = new Rect(row.xMax - manageWidth, row.y, manageWidth, row.height);
			var x = row.x + labelWidth;

			if (_selectedTemplate is null)
			{
				var color = GUI.color;
				GUI.color = Color.gray;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(new(x, row.y, manageRect.x - gap - x, row.height), Strings.Translated.TemplateNone);
				Text.Anchor = anchor;
				GUI.color = color;
			}
			else
			{
				var applyRect = new Rect(manageRect.x - gap - applyWidth, row.y, applyWidth, row.height);
				var selectRect = new Rect(x, row.y, applyRect.x - gap - x, row.height);

				if (Widgets.ButtonText(selectRect, _selectedTemplate + " ▼"))
				{
					var templateOptions = new List<FloatMenuOption>();
					foreach (var templateName in templates.Keys)
					{
						var currentTemplateName = templateName;
						templateOptions.Add(new(templateName, () => _selectedTemplate = currentTemplateName));
					}

					Find.WindowStack.Add(new FloatMenu(templateOptions));
				}

				TooltipHandler.TipRegion(selectRect, Strings.Translated.TemplateSelectTooltip);

				if (Widgets.ButtonText(applyRect, Strings.Translated.Apply))
					xenotypeChances.ApplyTemplate(templates[_selectedTemplate]);

				TooltipHandler.TipRegion(applyRect, Strings.Translated.TemplateApplyTooltip);
			}

			if (Widgets.ButtonText(manageRect, Strings.Translated.TemplateManage))
			{
				var templateDialog = new Dialog_Templates<T>(xenotypeChances);
				templateDialog.OnClosed = () =>
				{
					if (templateDialog.AppliedOrSavedTemplateName is not null)
						_selectedTemplate = templateDialog.AppliedOrSavedTemplateName;
				};

				Find.WindowStack.Add(templateDialog);
			}

			TooltipHandler.TipRegion(manageRect, Strings.Translated.TemplateManageTooltip);
		}

		private const float FOOTER_ROW_HEIGHT = 30f;

		private (float Value, string String) _allWeightSetterValue = (1, "1");

		/// <summary>FORKED: archite checkbox on the first row, mode, weight and reset buttons on the second</summary>
		private void DrawFooter(Rect rect, XenotypeChances<T> xenotypeChances)
		{
			const float gap = 6f;

			var color = GUI.color;
			GUI.color = new(1f, 1f, 1f, 0.3f);
			Widgets.DrawLineHorizontal(rect.x, rect.y + 2f, rect.width);
			GUI.color = color;

			// FORKED: order is templates, chance mode buttons, archite checkbox
			var templateRow = new Rect(rect.x, rect.y + 8f, rect.width, FOOTER_ROW_HEIGHT);
			DrawTemplateRow(templateRow, xenotypeChances);

			var architeRect = new Rect(rect.x, templateRow.yMax + 4f + FOOTER_ROW_HEIGHT + 4f, rect.width,
				FOOTER_ROW_HEIGHT);
			var architeCheckboxResult = xenotypeChances.AllowArchiteXenotypes;
			Widgets.CheckboxLabeled(architeRect, Strings.Translated.AllowArchiteXenotypes, ref architeCheckboxResult);
			xenotypeChances.AllowArchiteXenotypes = architeCheckboxResult;

			var row = new Rect(rect.x, templateRow.yMax + 4f, rect.width, FOOTER_ROW_HEIGHT);
			var onlyAbsolute = xenotypeChances.OnlyAbsoluteChancesAllowed;
			var onlyWeighted = xenotypeChances.OnlyWeightedChancesAllowed;
			var modeButtonCount = (onlyAbsolute ? 0 : 1) + (onlyWeighted ? 0 : 1);

			var resetWidth = Math.Max(70f, Text.CalcSize(Strings.Translated.Reset).x + 20f);
			var weightFieldWidth = 50f;
			var remaining = row.width - resetWidth - weightFieldWidth - (gap * (modeButtonCount + 2));
			var buttonWidth = remaining / (modeButtonCount + 1);

			var x = row.x;
			if (!onlyAbsolute)
			{
				if (Widgets.ButtonText(new(x, row.y, buttonWidth, row.height), Strings.Translated.AbsoluteToggle))
					xenotypeChances.SetIsAbsoluteForAllowed(true);

				x += buttonWidth + gap;
			}

			if (!onlyWeighted)
			{
				if (Widgets.ButtonText(new(x, row.y, buttonWidth, row.height), Strings.Translated.WeightedToggle))
					xenotypeChances.SetIsAbsoluteForAllowed(false);

				x += buttonWidth + gap;
			}

			var setWeightsClicked = Widgets.ButtonText(new(x, row.y, buttonWidth, row.height),
				Strings.Translated.WeightSetterButton);
			x += buttonWidth + 2f;

			var weightText = Widgets.TextField(new(x, row.y, weightFieldWidth, row.height), _allWeightSetterValue.String);
			Listing_StandardExtensions.InterpretWeightString(ref _allWeightSetterValue, weightText);
			if (setWeightsClicked)
				xenotypeChances.SetWeightForAllowedWeightedXenotypes(_allWeightSetterValue.Value);

			if (Widgets.ButtonText(new(row.xMax - resetWidth, row.y, resetWidth, row.height), Strings.Translated.Reset))
				xenotypeChances.Reset();
		}

		private static void InactiveLabel(Listing_Standard listing,
			KeyValuePair<string, XenotypeChanceConfig> xenotypeNameConfigPair)
		{
			var inactiveRect = listing.GetRect(Text.CalcHeight($"{Strings.Translated.Inactive}: ", listing.ColumnWidth)
				+ Listing_Standard.PinnableActionHeight
				+ (listing.verticalSpacing * 2f));
			
			var currentColor = GUI.color;
			GUI.color = Color.red with { a = 0.3f };
			GUI.DrawTexture(inactiveRect, BaseContent.WhiteTex);
			GUI.color = currentColor;
			
			if (Widgets.CloseButtonFor(inactiveRect))
				ModifiableXenotypeDatabase.RemoveCustomXenotype(xenotypeNameConfigPair.Key);

			listing.curY -= inactiveRect.height;

			var inactiveLabel = $"{Strings.Translated.Inactive}: {xenotypeNameConfigPair.Key}, {
				xenotypeNameConfigPair.Value.RawChanceValue / 10m}%";
			
			if (!xenotypeNameConfigPair.Value.IsAbsolute)
				inactiveLabel += $", {Strings.Translated.Weight}: {xenotypeNameConfigPair.Value.Weight}";

			listing.Label(inactiveLabel);
			listing.Gap(Listing_Standard.PinnableActionHeight + listing.verticalSpacing);
		}
	}

	public class EditorTab : Tab
	{
		private ScrollViewStatus _scrollViewStatus = new();
		public Listing_Standard Listing { get; } = new() { verticalSpacing = 4f };

		private enum SortMode { Name, Created, Modified, Type }

		private SortMode _sortMode = SortMode.Name;
		private bool _onlyShown;
		private string _searchText = "";
		private bool _sortDescending;

		private readonly Dictionary<string, (DateTime Created, DateTime Modified, string? Version)> _fileTimes = new();
		private float _fileTimesReadAt = -999f;

		private static readonly Color _dimTextColor = new(0.7f, 0.7f, 0.7f);

		private static readonly CompareInfo? _japaneseCompare = GetJapaneseCompare();

		private static CompareInfo? GetJapaneseCompare()
		{
			try
			{
				return CultureInfo.GetCultureInfo("ja-JP").CompareInfo;
			}
			catch
			{
				return null;
			}
		}

		/// <summary>Kana-aware order (hiragana and katakana sorted together) when the runtime supports it</summary>
		private static int CompareNames(string a, string b)
		{
			if (_japaneseCompare != null)
			{
				try
				{
					return _japaneseCompare.Compare(a, b,
						CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth);
				}
				catch
				{
					// fall through
				}
			}

			return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
		}

		private (DateTime Created, DateTime Modified, string? Version) FileTimes(string name)
		{
			if (Time.realtimeSinceStartup - _fileTimesReadAt > 2f)
			{
				_fileTimes.Clear();
				_fileTimesReadAt = Time.realtimeSinceStartup;
			}

			if (_fileTimes.TryGetValue(name, out var info))
				return info;

			info = (DateTime.MinValue, DateTime.MinValue, null);
			try
			{
				var path = GenFilePaths.AbsFilePathForXenotype(GenFile.SanitizedFileName(name));
				if (File.Exists(path))
					info = (File.GetCreationTime(path), File.GetLastWriteTime(path), ReadGameVersion(path));
			}
			catch
			{
				// keep defaults
			}

			return _fileTimes[name] = info;
		}

		/// <summary>The game version from the file's meta header, like "1.7.5021"</summary>
		private static string? ReadGameVersion(string path)
		{
			try
			{
				using var reader = System.Xml.XmlReader.Create(path);
				if (!reader.ReadToFollowing("gameVersion"))
					return null;

				var version = reader.ReadElementContentAsString().Trim();
				var spaceIndex = version.IndexOf(' ');
				return spaceIndex > 0 ? version[..spaceIndex] : version;
			}
			catch
			{
				return null;
			}
		}

		private static readonly Color _otherVersionColor = new(1f, 0.92f, 0.3f);

		/// <summary>Same idea as the vanilla file list: other major.minor versions are highlighted</summary>
		private static bool IsCurrentMinorVersion(string version)
			=> version.StartsWith(VersionControl.CurrentMajor + "." + VersionControl.CurrentMinor + ".",
				StringComparison.Ordinal);

		private static string FormatDate(DateTime date)
			=> date == DateTime.MinValue ? "-" : date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

		private void DrawSortButtons(Rect rect)
		{
			var label = Strings.Translated.SortBy;
			var labelWidth = Text.CalcSize(label).x + 8f;

			var anchor = Text.Anchor;
			Text.Anchor = TextAnchor.MiddleRight;
			var modes = new[]
			{
				(SortMode.Name, Strings.Translated.SortName),
				(SortMode.Created, Strings.Translated.SortCreated),
				(SortMode.Modified, Strings.Translated.SortModified),
				(SortMode.Type, Strings.Translated.SortType)
			};

			const float buttonWidth = 90f;
			var x = rect.xMax - ((buttonWidth + 4f) * modes.Length);
			Widgets.Label(new(x - labelWidth, rect.y, labelWidth, rect.height), label);
			Text.Anchor = anchor;

			foreach (var (mode, modeLabel) in modes)
			{
				var buttonRect = new Rect(x, rect.y, buttonWidth, rect.height);
				var selected = _sortMode == mode;
				var text = selected ? $"{modeLabel} {(_sortDescending ? "▼" : "▲")}" : modeLabel;

				if (selected)
					Widgets.DrawHighlightSelected(buttonRect);

				if (Widgets.ButtonText(buttonRect, text))
				{
					if (selected)
					{
						_sortDescending = !_sortDescending;
					}
					else
					{
						_sortMode = mode;
						// newest first is the more useful default for dates
						_sortDescending = mode is SortMode.Created or SortMode.Modified;
					}
				}

				x += buttonWidth + 4f;
			}
		}

		private int CompareXenotypes(KeyValuePair<string, ModifiableXenotype> a, KeyValuePair<string, ModifiableXenotype> b)
		{
			var result = _sortMode switch
			{
				SortMode.Created => FileTimes(a.Key).Created.CompareTo(FileTimes(b.Key).Created),
				SortMode.Modified => FileTimes(a.Key).Modified.CompareTo(FileTimes(b.Key).Modified),
				SortMode.Type => (b.Value.CustomXenotype?.inheritable ?? false).CompareTo(
					a.Value.CustomXenotype?.inheritable ?? false),
				_ => 0
			};

			if (result == 0)
				result = CompareNames(a.Key, b.Key);

			return _sortDescending ? -result : result;
		}

		/// <summary>FORKED: same row layout as the existing xenotypes tab, with type, creation date and sorting</summary>
		public override void DoWindowContents(Rect inRect)
		{
			var previousFont = Text.Font;
			Text.Font = GameFont.Tiny;
			// room for two lines of small text (date and version), at least as tall as the existing xenotypes rows
			var rowHeight = Math.Max(32f, (Text.LineHeight * 2f) + 4f);
			Text.Font = previousFont;

			var makeButtonWidth = Math.Max(160f, Text.CalcSize(Strings.Translated.MakeYourOwn).x + 40f);
			if (Widgets.ButtonText(new(inRect.x, inRect.y, makeButtonWidth, 30f), "+ " + Strings.Translated.MakeYourOwn))
				Find.WindowStack.Add(new Dialog_CreateXenotype(HarmonyPatches.StartingPawnUtility.MAGIC_NUMBER, null));

			DrawSortButtons(new(inRect.x + makeButtonWidth + 10f, inRect.y, inRect.width - makeButtonWidth - 30f, 30f));

			inRect.yMin += 40f;

			// same search box as the existing xenotypes tab, with the visibility filter next to it
			var searchFieldRect = DrawSearchBox(ref inRect, ref _searchText);
			var onlyShownWidth = Text.CalcSize(Strings.Translated.OnlyShownXenotypes).x + 40f;
			Widgets.CheckboxLabeled(new(searchFieldRect.xMax + 20f, searchFieldRect.y + 3f, onlyShownWidth, 24f),
				Strings.Translated.OnlyShownXenotypes, ref _onlyShown, placeCheckboxNearText: true);

			using var listingScope = new ScrollableListingScope(inRect, _scrollViewStatus, Listing);

			var buttonWidth = Math.Max(80f, Text.CalcSize(Strings.Translated.Edit).x + 24f);
			var deleteSize = Math.Min(rowHeight - 4f, 28f);
			var font = Text.Font;
			Text.Font = GameFont.Tiny;
			var dateWidth = Text.CalcSize("0000-00-00 00:00").x + 12f;
			Text.Font = font;
			var typeWidth = Math.Max(Text.CalcSize(Strings.Translated.Germline).x,
				Text.CalcSize(Strings.Translated.Xenogerm).x) + 12f;

			var customXenotypes = ModifiableXenotypeDatabase.CustomXenotypes
				.Where(static pair => pair.Value is not ModifiableXenotype.Generated)
				.ToList();
			customXenotypes.Sort(CompareXenotypes);

			foreach (var customXenotype in customXenotypes)
			{
				var hidden = CustomXenotypeVisibility.IsHidden(customXenotype.Key);
				if ((hidden && _onlyShown) || !MatchesSearch(_searchText, customXenotype.Key))
					continue;

				var fullRowRect = Listing.GetRect(rowHeight);
				if (Mouse.IsOver(fullRowRect))
					Widgets.DrawHighlight(fullRowRect);

				// visibility checkbox: unchecked xenotypes are left out of the faction, meme and pawnkind lists
				var checkboxRect = new Rect(fullRowRect.x + 2f, fullRowRect.center.y - 12f, 24f, 24f);
				var shown = !hidden;
				Widgets.Checkbox(checkboxRect.position, ref shown);
				TooltipHandler.TipRegion(checkboxRect, Strings.Translated.ShowInListsTooltip);
				if (shown == hidden)
					CustomXenotypeVisibility.SetHidden(customXenotype.Key, !shown);

				var rowRect = fullRowRect with { xMin = checkboxRect.xMax + 6f };
				var rowColor = GUI.color;
				if (hidden)
					GUI.color = rowColor with { a = rowColor.a * 0.5f };

				var custom = customXenotype.Value.CustomXenotype;
				if (custom?.IconDef?.Icon is { } icon)
				{
					var color = GUI.color;
					GUI.color = XenotypeDef.IconColor;
					GUI.DrawTexture(new(rowRect.x, rowRect.y + 1f, rowHeight - 2f, rowHeight - 2f), icon);
					GUI.color = color;
				}

				var deleteRect = new Rect(rowRect.xMax - deleteSize - 4f, rowRect.center.y - (deleteSize / 2f), deleteSize,
					deleteSize);
				var editRect = new Rect(deleteRect.x - 8f - buttonWidth, rowRect.center.y - 14f, buttonWidth, 28f);
				var dateRect = new Rect(editRect.x - 8f - dateWidth, rowRect.y, dateWidth, rowHeight);
				var typeRect = new Rect(dateRect.x - typeWidth, rowRect.y, typeWidth, rowHeight);
				var labelRect = new Rect(rowRect.x + rowHeight + 6f, rowRect.y,
					typeRect.x - 6f - (rowRect.x + rowHeight + 6f), rowHeight);

				var times = FileTimes(customXenotype.Key);
				var shownDate = _sortMode == SortMode.Modified ? times.Modified : times.Created;

				var anchor = Text.Anchor;
				var textColor = GUI.color;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(labelRect, customXenotype.Key.CapitalizeFirst().Truncate(labelRect.width));

				GUI.color = _dimTextColor;
				Widgets.Label(typeRect, custom?.inheritable ?? false
					? Strings.Translated.Germline
					: Strings.Translated.Xenogerm);

				// date and version in small text, like the vanilla save and load list
				GUI.color = textColor;
				Text.Anchor = anchor;
				Text.Font = GameFont.Tiny;
				var lineHeight = Text.LineHeight;
				var dateTop = rowRect.y + ((rowHeight - (lineHeight * 2f)) / 2f);

				GUI.color = _dimTextColor;
				Widgets.Label(new(dateRect.x, dateTop, dateRect.width, lineHeight), FormatDate(shownDate));

				if (times.Version is { } version)
				{
					GUI.color = IsCurrentMinorVersion(version) ? _dimTextColor : _otherVersionColor;
					Widgets.Label(new(dateRect.x, dateTop + lineHeight, dateRect.width, lineHeight), version);
				}

				GUI.color = textColor;
				Text.Font = font;

				TooltipHandler.TipRegion(dateRect, $"{Strings.Translated.SortCreated}: {FormatDate(times.Created)}\n{
					Strings.Translated.SortModified}: {FormatDate(times.Modified)}");

				if (Widgets.ButtonText(editRect, Strings.Translated.Edit))
					Find.WindowStack.Add((Dialog_CreateXenotype?)CreateXenotypeDialogFor(customXenotype));

				TooltipHandler.TipRegion(deleteRect, "Delete".Translate());
				if (Widgets.ButtonImage(deleteRect.ContractedBy(2f), TexButton.Delete, Color.white, GenUI.SubtleMouseoverColor))
					OpenDeletionDialog(customXenotype.Value);

				GUI.color = rowColor;
			}
		}

		public static void OpenDeletionDialog(ModifiableXenotype xenotype)
			=> Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(Strings.ConfirmDelete.Translate(xenotype.Name),
				()
					=> ModifiableXenotypeDatabase.DeleteCustomXenotype(xenotype.Name), destructive: true));

		public static Dialog_CreateXenotype CreateXenotypeDialogFor(
			KeyValuePair<string, ModifiableXenotype> customXenotype)
		{
			var createXenotypeDialog = new Dialog_CreateXenotype(HarmonyPatches.StartingPawnUtility.MAGIC_NUMBER, null)
			{
				xenotypeName = customXenotype.Key
			};
			
			createXenotypeDialog.selectedGenes.Clear();
			createXenotypeDialog.selectedGenes.AddRange(customXenotype.Value.CustomXenotype!.genes);
			createXenotypeDialog.inheritable = customXenotype.Value.CustomXenotype.inheritable;
			createXenotypeDialog.OnGenesChanged();
			
			createXenotypeDialog.ignoreRestrictions
				= createXenotypeDialog.selectedGenes.Any(static def => def.biostatArc > 0)
				|| !createXenotypeDialog.WithinAcceptableBiostatLimits(false);
			
			return createXenotypeDialog;
		}
	}

	/// <summary>FORKED: list of existing xenotype defs, with buttons to edit their genes, name and description</summary>
	public class ExistingXenotypesTab : Tab
	{
		private readonly ScrollViewStatus _scrollViewStatus = new();
		private string _searchText = "";
		private List<XenotypeDef>? _editableDefs;
		public Listing_Standard Listing { get; } = new() { verticalSpacing = 4f };

		public override void DoWindowContents(Rect inRect)
		{
			const float rowHeight = 32f;

			Text.Font = GameFont.Tiny;
			var hintHeight = Text.CalcHeight(Strings.Translated.ExistingXenotypesHint, inRect.width);
			Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, hintHeight), Strings.Translated.ExistingXenotypesHint);
			Text.Font = GameFont.Small;
			inRect.yMin += hintHeight + 6f;

			DrawSearchBox(ref inRect, ref _searchText);

			using var listingScope = new ScrollableListingScope(inRect, _scrollViewStatus, Listing);

			_editableDefs ??= XenotypeDefEditDatabase.EditableDefs;
			string? currentGroup = null;

			foreach (var def in _editableDefs)
			{
				if (!MatchesSearch(_searchText, def.label, def.defName))
					continue;

				var group = XenotypeGroups.HeaderFor(def);
				if (group != currentGroup)
				{
					currentGroup = group;
					if (group != null)
						XenotypeGroups.DrawHeader(Listing, group);
				}

				var rowRect = Listing.GetRect(rowHeight);
				var edited = XenotypeDefEditDatabase.IsEdited(def);

				if (edited)
					Widgets.DrawHighlightSelected(rowRect);
				else if (Mouse.IsOver(rowRect))
					Widgets.DrawHighlight(rowRect);

				var color = GUI.color;
				GUI.color = XenotypeDef.IconColor;
				GUI.DrawTexture(new(rowRect.x, rowRect.y + 1f, rowHeight - 2f, rowHeight - 2f), def.Icon);
				GUI.color = color;

				// FORKED: fixed columns sized to the translated labels; the reset column stays empty for unedited rows
				var buttonWidth = Math.Max(80f, Math.Max(Text.CalcSize(Strings.Translated.Genes).x,
					Text.CalcSize(Strings.Translated.Description).x) + 24f);
				const float resetSize = rowHeight - 4f;
				var resetRect = new Rect(rowRect.xMax - resetSize - 4f, rowRect.y + 2f, resetSize, resetSize);
				var descriptionRect = new Rect(resetRect.x - 8f - buttonWidth, rowRect.y + 2f, buttonWidth, rowHeight - 4f);
				var genesButtonRect = descriptionRect with { x = descriptionRect.x - 4f - buttonWidth };

				var labelRect = new Rect(rowRect.x + rowHeight + 6f, rowRect.y,
					genesButtonRect.x - 6f - (rowRect.x + rowHeight + 6f), rowHeight);

				var label = $"{def.LabelCap} ({def.defName})";
				if (edited)
					label += $" [{Strings.Translated.Edited}]";

				var anchor = Text.Anchor;
				Text.Anchor = TextAnchor.MiddleLeft;
				Widgets.Label(labelRect, label.Truncate(labelRect.width));
				Text.Anchor = anchor;
				TooltipHandler.TipRegion(labelRect, $"{def.LabelCap}\n{def.modContentPack?.Name ?? ""}\n\n{def.description}");

				if (def == XenotypeDefOf.Baseliner)
					TooltipHandler.TipRegion(genesButtonRect, Strings.Translated.BaselinerEditHint);

				if (Widgets.ButtonText(genesButtonRect, Strings.Translated.Genes))
					Find.WindowStack.Add(new Dialog_EditXenotypeDef(def));

				if (Widgets.ButtonText(descriptionRect, Strings.Translated.Description))
					Find.WindowStack.Add(new Dialog_EditXenotypeDescription(def));

				if (!edited)
					continue;

				TooltipHandler.TipRegion(resetRect, Strings.Translated.ResetEdit);
				if (Widgets.ButtonText(resetRect, "↺"))
				{
					Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
						Strings.Translated.ConfirmResetEdit + "\n\n" + def.LabelCap,
						() => XenotypeDefEditDatabase.Reset(def), destructive: true));
				}
			}
		}
	}

	private static Tab _currentTab = Tabs.First();
	private static readonly List<TabRecord> _chanceTabList = [];
	private static readonly List<TabRecord> _editTabList = [];

	public class TabRecord : Verse.TabRecord
	{
		public Tab Tab { get; }
		public AccessTools.FieldRef<Tab> CurrentTab { get; }
		public TabRecord(Tab tab, AccessTools.FieldRef<Tab> currentTab) : base(tab.Title, null, null)
		{
			Tab = tab;
			CurrentTab = currentTab;
			clickedAction = () => CurrentTab() = Tab;
			selectedGetter = () => CurrentTab() == Tab;
		}
	}
}
