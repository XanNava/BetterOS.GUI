using System.Text.Json;

using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace BetterOS.Gui;

// First launch: asks for a user name, keeps it in profile.json beside settings.json, and makes it the terminal
// command that starts BetterOS (Gui.LaunchCommand.cs). Shown right after the license notice and before the
// layout is built; "Exit BetterOS" closes the app. Once a name is saved nothing is asked again; each later start
// only points the command's launcher at the build that is running. The dialog says plainly that the name is
// the command. Set BETTEROS_SKIP_FIRST_LAUNCH=1 to skip it (scripts and tests that start the GUI).
internal static class FirstLaunch {
	public static string ProfileFile => Path.Combine(GuiStore.Folder, "profile.json");

	// True to go on starting. False: the user chose Exit.
	public static async Task<bool> EnsureAsync(XamlRoot? root) {
		if (Environment.GetEnvironmentVariable("BETTEROS_SKIP_FIRST_LAUNCH") == "1") {
			return true;
		}

		var profile = Load();

		if (profile is not null) {
			if (Environment.ProcessPath is { } running) {
				LaunchCommand.Refresh(profile.Command, running);
			}

			return true;
		}

		var name = await AskAsync(root);

		if (name is null) {
			return false;
		}

		Save(new Profile { UserName = name, Command = name, CreatedAt = DateTimeOffset.Now });
		var problem = Environment.ProcessPath is { } path
			? LaunchCommand.Create(name, path)
			: "BetterOS could not tell where it is installed.";
		await TellAsync(root, name, problem);
		return true;
	}

	private static async Task<string?> AskAsync(XamlRoot? root) {
		var box = new TextBox { PlaceholderText = "for example: sam", MaxLength = LaunchCommand.MaxLength, Text = Suggest() };
		var preview = new TextBlock { FontFamily = new FontFamily("Consolas") };
		var message = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };

		var body = new StackPanel { Spacing = 12 };
		body.Children.Add(new TextBlock { Text = "Choose a user name for BetterOS on this computer.", TextWrapping = TextWrapping.Wrap });
		body.Children.Add(box);
		body.Children.Add(preview);
		body.Children.Add(message);
		body.Children.Add(new TextBlock {
			Text = "Note: this name is also the command you type in a terminal to start BetterOS. If you choose \"sam\", "
				+ "opening any new terminal and typing  sam  starts BetterOS. BetterOS puts a small launcher for it in its own "
				+ "folder (%LocalAppData%\\BetterOS\\bin) and adds that folder to your user PATH. Nothing else on your computer is changed.",
			TextWrapping = TextWrapping.Wrap,
			Opacity = 0.85
		});

		var dialog = new ContentDialog {
			Title = "Welcome to BetterOS",
			Content = body,
			PrimaryButtonText = "Save and create my command",
			CloseButtonText = "Exit BetterOS",
			DefaultButton = ContentDialogButton.Primary,
			XamlRoot = root
		};

		void Update() {
			var text = box.Text.Trim();
			var error = LaunchCommand.Validate(text);
			var conflict = error is null ? LaunchCommand.FindConflict(text) : null;

			if (conflict is { Blocking: true }) {
				error = $"A program named \"{text}\" already exists ({conflict.Path}). Choose another name.";
			}

			preview.Text = error is null ? $"Terminal command:  {text}" : "Terminal command:  (choose a name)";

			if (error is not null) {
				message.Text = error;
				message.Foreground = new SolidColorBrush(Colors.IndianRed);
			}
			else if (conflict is not null) {
				message.Text = $"This replaces your existing \"{text}\" command ({conflict.Path}) in new terminals.";
				message.Foreground = preview.Foreground;
			}
			else {
				message.Text = "";
			}

			message.Visibility = message.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
			dialog.IsPrimaryButtonEnabled = error is null;
		}

		box.TextChanged += (_, _) => Update();
		Update();

		return await Diagnostics.ShowDialogAsync(dialog) == ContentDialogResult.Primary ? box.Text.Trim() : null;
	}

	private static async Task TellAsync(XamlRoot? root, string name, string? problem) {
		var text = problem is null
			? $"Open a new terminal window and type  {name}  to start BetterOS. Terminal windows that are already open will not know the command until you open a new one."
			: $"Your name is saved, but the terminal command could not be created: {problem}\n\nBetterOS tries again each time it starts.";

		await Diagnostics.ShowDialogAsync(new ContentDialog {
			Title = problem is null ? "Your command is ready" : "Name saved",
			Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
			CloseButtonText = "OK",
			XamlRoot = root
		});
	}

	// A first guess from the Windows account name, made valid.
	internal static string Suggest() {
		var letters = new string(Environment.UserName.Where(char.IsAsciiLetterOrDigit).ToArray()).ToLowerInvariant();

		while (letters.Length > 0 && !char.IsAsciiLetter(letters[0])) {
			letters = letters[1..];
		}

		if (letters.Length > LaunchCommand.MaxLength) {
			letters = letters[..LaunchCommand.MaxLength];
		}

		return LaunchCommand.Validate(letters) is null ? letters : "betteros";
	}

	internal static Profile? Load() {
		try {
			return File.Exists(ProfileFile)
				&& JsonSerializer.Deserialize<Profile>(File.ReadAllText(ProfileFile), GuiStore.JsonOptions) is { Command.Length: > 0 } profile
				? profile
				: null;
		}
		catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException) {
			// Unreadable counts as not set up: ask again.
			return null;
		}
	}

	private static void Save(Profile profile) {
		try {
			GuiStore.EnsureFolder();
			var temporary = ProfileFile + ".tmp";
			File.WriteAllText(temporary, JsonSerializer.Serialize(profile, GuiStore.JsonOptions));
			File.Move(temporary, ProfileFile, overwrite: true);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
			// Asked again next start, which is better than not saying so.
			Diagnostics.Report("Saving the user name", exception, quiet: true);
		}
	}

	internal sealed class Profile {
		public string UserName { get; set; } = "";

		public string Command { get; set; } = "";

		public DateTimeOffset CreatedAt { get; set; }
	}
}
