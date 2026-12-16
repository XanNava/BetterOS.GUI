using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;

namespace BetterOS.Gui;

// The terminal command that starts BetterOS. The user picks its name on first launch (Gui.FirstLaunch.cs); this
// is everything about it that needs no window: what a name may be, the little launcher file the command runs,
// and putting that file's folder on the user's PATH. The launcher lives in %LocalAppData%\BetterOS\bin and is a
// .cmd that starts the GUI exe that is running right now (the GUI alternates between build slots, so it is
// rewritten at every start). The PATH change is made for the current user only (HKCU), at the front, so the
// command wins over later entries of the user PATH. Windows only; elsewhere nothing is created.
internal static class LaunchCommand {
	public const int MaxLength = 32;

	private static readonly Regex Shape = new(@"^[A-Za-z][A-Za-z0-9_-]{0,31}$", RegexOptions.Compiled);

	// Names that would hide a command Windows or everyday tools rely on.
	private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase) {
		"cmd", "dir", "copy", "move", "del", "erase", "type", "echo", "set", "start", "cd", "md", "mkdir", "rd", "rmdir",
		"ren", "rename", "path", "title", "cls", "exit", "call", "if", "for", "goto", "pause", "rem", "ver", "vol",
		"date", "time", "prompt", "mode", "more", "sort", "find", "findstr", "tree", "attrib", "assoc", "ftype",
		"pushd", "popd", "mklink", "net", "sc", "reg", "ping", "ssh", "scp", "curl", "tar", "where", "wsl", "winget",
		"taskkill", "tasklist", "shutdown", "schtasks", "explorer", "notepad", "powershell", "pwsh",
		"git", "gh", "dotnet", "node", "npm", "npx", "python", "pip", "code", "claude", "docker", "aws", "java", "cargo", "rustc"
	};

	public static string BinFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BetterOS", "bin");

	public static string ShimPath(string command) => Path.Combine(BinFolder, command + ".cmd");

	// Null when the name is fine, otherwise what to tell the user.
	public static string? Validate(string? name) {
		if (string.IsNullOrWhiteSpace(name)) {
			return "Type a name.";
		}

		if (!Shape.IsMatch(name)) {
			return $"Use letters, digits, - or _, start with a letter, no spaces (up to {MaxLength} characters).";
		}

		if (Reserved.Contains(name)) {
			return $"\"{name}\" is a command that Windows or a common tool already uses. Choose another name.";
		}

		return null;
	}

	internal sealed record Conflict(string Path, bool Blocking);

	// A program with this name already on the PATH. One under the user's own profile is only a warning (the new
	// command comes first and wins); one anywhere else (Windows, Program Files) blocks the name.
	internal static Conflict? FindConflict(string command, string? path = null) {
		var folders = (path ?? Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries);
		var extensions = (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD").Split(';', StringSplitOptions.RemoveEmptyEntries);
		var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\') + "\\";
		var own = Path.TrimEndingDirectorySeparator(BinFolder);

		foreach (var raw in folders) {
			string folder;

			try {
				folder = Environment.ExpandEnvironmentVariables(raw.Trim().Trim('"'));
			}
			catch (ArgumentException) {
				continue;
			}

			if (folder.Length == 0 || string.Equals(Path.TrimEndingDirectorySeparator(folder), own, StringComparison.OrdinalIgnoreCase)) {
				continue;
			}

			foreach (var extension in extensions) {
				string candidate;

				try {
					candidate = Path.Combine(folder, command + extension);
				}
				catch (ArgumentException) {
					continue;
				}

				if (File.Exists(candidate)) {
					return new Conflict(candidate, Blocking: !candidate.StartsWith(profile, StringComparison.OrdinalIgnoreCase));
				}
			}
		}

		return null;
	}

	// What the launcher says: start the GUI and give the terminal back. The command's own arguments are passed on.
	public static string ShimText(string exePath) => "@echo off\r\nstart \"\" \"" + exePath + "\" %*\r\n";

	// Writes the launcher unless it already says the same thing. No byte-order mark: cmd.exe chokes on one.
	public static void WriteShim(string command, string exePath, string? folder = null) {
		var directory = folder ?? BinFolder;
		Directory.CreateDirectory(directory);
		var path = Path.Combine(directory, command + ".cmd");
		var text = ShimText(exePath);

		if (File.Exists(path) && File.ReadAllText(path) == text) {
			return;
		}

		var temporary = path + ".tmp";
		File.WriteAllText(temporary, text, new UTF8Encoding(false));
		File.Move(temporary, path, overwrite: true);
	}

	// The new PATH with the folder at the front, or null when it is already there.
	public static string? PrependToPath(string existing, string folder) {
		var wanted = folder.TrimEnd('\\');

		foreach (var entry in existing.Split(';', StringSplitOptions.RemoveEmptyEntries)) {
			if (string.Equals(entry.Trim().TrimEnd('\\'), wanted, StringComparison.OrdinalIgnoreCase)) {
				return null;
			}
		}

		return existing.Length == 0 ? folder : folder + ";" + existing;
	}

	// Makes the command: the launcher, and its folder on the user's PATH. Null when done, otherwise why not.
	public static string? Create(string command, string exePath) {
		try {
			WriteShim(command, exePath);

			if (OperatingSystem.IsWindows()) {
				EnsureOnUserPath(BinFolder);
			}

			return null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException) {
			return exception.Message;
		}
	}

	// At every start: point the launcher at the build that is running now, and make it again if it went missing.
	public static void Refresh(string command, string exePath) {
		try {
			if (File.Exists(ShimPath(command))) {
				WriteShim(command, exePath);
			}
			else {
				Create(command, exePath);
			}
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			// The old launcher still works as long as that build exists; try again next start.
		}
	}

	[SupportedOSPlatform("windows")]
	private static void EnsureOnUserPath(string folder) {
		using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey("Environment", writable: true);
		var existing = key.GetValue("Path", "", Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
		var updated = PrependToPath(existing, folder);

		if (updated is null) {
			return;
		}

		key.SetValue("Path", updated, Microsoft.Win32.RegistryValueKind.ExpandString);

		// Tell running programs (Explorer, so new terminals) that the environment changed.
		try {
			SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, UIntPtr.Zero, "Environment", 0x0002, 3000, out _);
		}
		catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException) {
		}
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, UIntPtr wParam, string lParam, uint flags, uint timeout, out UIntPtr result);
}
