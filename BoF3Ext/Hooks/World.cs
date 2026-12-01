using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace BoF3Ext.Hooks;


static class World {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int GetSaveFileCountHook() {
		var entries = Game.World.SaveFileEntries;
		entries.Clear();
		var count = 0;

		for (int i = 0; i < entries.Length; i++) {
			var filename = $"Saves/{i:X2}.dat";

			if (!File.Exists(filename))
				continue;

			ref var entry = ref entries[count++];
			Encoding.ASCII.GetBytes(filename, entry.FileName);
			entry.Size = (uint)new FileInfo(filename).Length;
		}

		return count;
	}


	public static unsafe void Enable() {
		Directory.CreateDirectory("Saves");
		"Saves/%02X.dat\0"u8.CopyTo(Game.World.SaveFileNameFormat);

		Game.World.HookGetSaveFileCount(&GetSaveFileCountHook);
	}
}
