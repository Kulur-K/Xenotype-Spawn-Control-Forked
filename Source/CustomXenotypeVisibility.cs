// Copyright (c) 2026 Kulur
// This Source Code Form is subject to the terms of the MIT license.
// If a copy of the license was not distributed with this file,
// You can obtain one at https://opensource.org/licenses/MIT/.

namespace XenotypeSpawnControl;

/// <summary>
/// FORKED: Custom xenotypes the user hid from the faction, meme and pawnkind lists, e.g. drafts and old versions.
/// Only affects the settings lists. Hidden xenotypes with a chance above 0 are still listed, so active settings
/// never disappear.
/// </summary>
public static class CustomXenotypeVisibility
{
	private static HashSet<string> _hidden = [];

	public static bool IsHidden(string name) => _hidden.Contains(name);

	public static void SetHidden(string name, bool hidden)
	{
		if (hidden ? _hidden.Add(name) : _hidden.Remove(name))
			XenotypeDiversityMod.Settings.Write();
	}

	public static void ExposeData()
	{
		Scribe_Collections.Look(ref _hidden, "HiddenCustomXenotypes", LookMode.Value);
		_hidden ??= [];
	}
}
