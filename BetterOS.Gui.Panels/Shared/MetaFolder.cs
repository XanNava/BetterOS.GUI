using System.Collections.Concurrent;

namespace BetterOS.Gui.Panels;

// A folder's own BetterOS data (run logs, deleted workers, pasted images) lives in <folder>\.betteros. Before the
// rename it was <folder>\.alexander. Of() gives the .betteros path and, the first time a folder is asked about,
// renames an existing .alexander folder to .betteros so nothing already saved there is lost; if that fails (in
// use) the old folder is used until the next start. A copy of BetterOS.Shared.MetaFolder: this project is
// built by the GUI on its own and cannot link files from outside its folder.
internal static class MetaFolder {
	private const string Name = ".betteros";
	private const string OldName = ".alexander";

	private static readonly ConcurrentDictionary<string, string> Resolved = new(StringComparer.OrdinalIgnoreCase);

	public static string Of(string folder) {
		if (Resolved.TryGetValue(folder, out var known)) {
			return known;
		}

		var current = Path.Combine(folder, Name);
		var old = Path.Combine(folder, OldName);

		if (!Directory.Exists(current) && Directory.Exists(old)) {
			try {
				Directory.Move(old, current);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
				return Directory.Exists(current) ? current : old;
			}
		}

		Resolved[folder] = current;
		return current;
	}
}
