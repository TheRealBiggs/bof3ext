
using BoF3Ext.Generators;

namespace BoF3;


public static partial class Overworld {
	[GameFunction(0x401D00, hookable: true)]
	public static partial void UpdateLocationPanel_Area016();

	[GameFunction(0x403E00, hookable: true)]
	public static partial void UpdateLocationPanel_Area033();

	[GameFunction(0x407CC0, hookable: true)]
	public static partial void UpdateLocationPanel_Area045();

	[GameFunction(0x40BA40, hookable: true)]
	public static partial void UpdateLocationPanel_Area065();

	[GameFunction(0x40FDE0, hookable: true)]
	public static partial void UpdateLocationPanel_Area087();

	[GameFunction(0x410F10, hookable: true)]
	public static partial void UpdateLocationPanel_Area088();

	[GameFunction(0x414760, hookable: true)]
	public static partial void UpdateLocationPanel_Unknown();

	[GameFunction(0x418D60, hookable: true)]
	public static partial void UpdateLocationPanel_Area115();

	[GameFunction(0x41ABF0, hookable: true)]
	public static partial void UpdateLocationPanel_Area121();

	[GameFunction(0x423A80, hookable: true)]
	public static partial void UpdateLocationPanel_Area151();

	[GameFunction(0x424AC0, hookable: true)]
	public static partial void UpdateLocationPanel_Area152();
}
