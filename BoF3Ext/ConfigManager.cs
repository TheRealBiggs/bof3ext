using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BoF3Ext;


partial class ConfigManager : Singleton<ConfigManager> {
	class Config {
		[method: JsonConstructor] public record struct WindowConfig(int Width = 640, int Height = 480, bool Fullscreen = false);
		[method: JsonConstructor] public record struct RenderConfig(float Scale = 0.0f);
		[method: JsonConstructor] public record struct TextConfig(string Language = "en-us", bool UseHdFont = true);
		[method: JsonConstructor] public record struct DebugConfig(bool EnableConsole = false, bool DumpTextures = false);


		public WindowConfig Window { get; set; } = new(640, 480, false);
		public RenderConfig Render { get; set; } = new(0.0f);
		public TextConfig Text { get; set; } = new("en-us", true);
		public DebugConfig Debug { get; set; } = new(false, false);
	}

	[JsonSourceGenerationOptions(
		PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
		ReadCommentHandling = JsonCommentHandling.Skip
	)]
	[JsonSerializable(typeof(Config))]
	partial class ConfigJsonContext : JsonSerializerContext;


	public Maths.Size WindowSize {
		get => new(config.Window.Width, config.Window.Height);
		set => config.Window = new(value.Width, value.Height, config.Window.Fullscreen);
	}

	public bool WindowIsFullscreen
		=> config.Window.Fullscreen;

	public float RenderScale
		=> config.Render.Scale == 0 ? config.Window.Height / 240.0f : config.Render.Scale;

	public string Language
		=> config.Text.Language;

	public bool UseHdFont
		=> config.Text.UseHdFont;

	public bool EnableConsole
		=> config.Debug.EnableConsole;

#if DEBUG
	public bool DumpTextures
		=> config.Debug.DumpTextures;
#endif

	public int ScaledRenderWidth
		=> (int)Math.Ceiling(config.Window.Width * 240.0f / config.Window.Height);

	public int RenderWidthDiff
		=> ScaledRenderWidth - 320;

	public int HalfRenderWidthDiff
		=> (int)Math.Round((ScaledRenderWidth - 320) / 2.0f);


	Config config = new();


	public void Initialise() {
		if (!File.Exists("bof3ext.json")) {
			Console.WriteLine("'bof3ext.json' not found. Falling back to default config values.");

			return;
		}

		try {
			var cfg = JsonSerializer.Deserialize(File.ReadAllText("bof3ext.json"), ConfigJsonContext.Default.Config);

			if (cfg == null) {
				Console.WriteLine(
					"Failed to parse 'bof3ext.json'. Please download the latest version. Falling back to default config values."
				);

				return;
			}

			config = cfg;
		} catch (Exception) {
			Console.WriteLine(
					"Failed to parse 'bof3ext.json'. Please download the latest version. Falling back to default config values."
				);
		}
	}
}