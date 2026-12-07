namespace BoF3Ext.Patches;


static class Audio {
	public static unsafe void Apply() {
		// Fix BGM resume after battle
		ProtectedMemory.WriteCall(0x495FE9, (delegate* unmanaged[Cdecl]<void>)&Hooks.Audio.PauseFieldBgm, 23);
		ProtectedMemory.WriteCall(0x4961B0, (delegate* unmanaged[Cdecl]<void>)&Hooks.Audio.ResumeFieldBgm, 37);
	}
}
