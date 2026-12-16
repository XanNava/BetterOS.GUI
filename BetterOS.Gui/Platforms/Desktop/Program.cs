using Uno.UI.Hosting;

namespace BetterOS.Gui;

// Desktop entry point. Uno picks the first host that works on the
// machine it's running on: X11 or the Linux framebuffer, macOS, or Win32.
internal static class Program {
	[STAThread]
	public static void Main(string[] args) {
		// Before anything reads %AppData%\BetterOS: carry over the old %AppData%\Alexander (see Shared.LegacyData).
		global::BetterOS.Shared.LegacyData.MigrateAppData();

		// A see-through window (Settings > See-through) on Uno 6.7's Win32 host leaves stale pixels
		// with the GPU renderers (unoplatform/uno#24926): with a backdrop on, draw in software.
		// Decided at start, so changing the backdrop shows its best after the next restart.
		try {
			if (GuiStore.LoadSettings().Backdrop != "none") {
				Uno.UI.FeatureConfiguration.Rendering.UseOpenGLOnWin32 = false;
				Uno.UI.FeatureConfiguration.Rendering.UseVulkanOnWin32 = false;
			}
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) {
		}

		var host = UnoPlatformHostBuilder.Create()
			.App(() => new App())
			.UseX11()
			.UseLinuxFrameBuffer()
			.UseMacOS()
			.UseWin32()
			.Build();
		
		host.Run();
	}
}
