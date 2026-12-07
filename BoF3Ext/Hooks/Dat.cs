using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Dat {
	public static int LastLoadedDatFileId;
	public static int LoadingDatFileId = -1;


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadDatFileHook(int id) {
		Console.WriteLine($"LoadDatFile: {id} - {BoF3.Dat.FileNames[id]}");

		if (id == 2 || (id >= 210 && id <= 251) || id == 549)
			LastLoadedDatFileId = id;

		LoadingDatFileId = id;
		BoF3.Dat.OriginalLoadDatFile(id);
		LoadingDatFileId = -1;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadDatFile2Hook(int id) {
		Console.WriteLine($"LoadDatFile2: {id} - {BoF3.Dat.FileNames[id]}");

		LoadingDatFileId = id;
		BoF3.Dat.OriginalLoadDatFile2(id);
		LoadingDatFileId = -1;
	}


	public static unsafe void Enable() {
		BoF3.Dat.HookLoadDatFile(&LoadDatFileHook);
		BoF3.Dat.HookLoadDatFile2(&LoadDatFile2Hook);
	}
}