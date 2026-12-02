
using BoF3Ext.Generators;

namespace BoF3;


public static partial class Overworld {
	[GameFunction(0x403E00, hookable: true)]
	public static partial void UpdateLocationPanel();
}