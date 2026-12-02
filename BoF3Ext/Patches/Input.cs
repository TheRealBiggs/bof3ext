using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe ResetButtonMappingsSig = delegate* unmanaged[Cdecl]<void>;

namespace BoF3Ext.Patches;


static class Input {
	static readonly BoF3.Input.Buttons[] NewDefaultButtonMappings = [
		BoF3.Input.Buttons.Cross | BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2,	// Speak
		BoF3.Input.Buttons.Circle,													// Move
		BoF3.Input.Buttons.Square,													// Menu
		BoF3.Input.Buttons.R1,														// View
		BoF3.Input.Buttons.L1,														// Change
		BoF3.Input.Buttons.Select,													// Select
		BoF3.Input.Buttons.Triangle,												// Action
		BoF3.Input.Buttons.Cross | BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2,	// Confirm
		BoF3.Input.Buttons.Triangle	// Cancel
	];


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void ResetButtonMappings() {
		BoF3.Input.CurrentButtonMappings = NewDefaultButtonMappings;
	}


	public static unsafe void Apply() {
		// Overwrite default button mappings
		BoF3.Input.DefaultButtonMappings = NewDefaultButtonMappings;

		// Use Square to unequip during battle
		// Needed because the gamepad replacement code causes a conflict, due to the
		//   PC port hard-coding triangle for unequip.
		ProtectedMemory.Write(0x448EDC, (byte)BoF3.Input.Buttons.Square);

		// Use Square to return a learned skill to Skill Notes
		ProtectedMemory.Write(0x584920, (byte)BoF3.Input.Buttons.Square);

		// Use Square to unequip selected item on equipment screen
		ProtectedMemory.Write(0x58C9DF, (byte)BoF3.Input.Buttons.Square);

		ProtectedMemory.WriteCall(0x460FDE, (ResetButtonMappingsSig)(&ResetButtonMappings), trailingNopCount: 49);
		ProtectedMemory.WriteCall(0x588629, (ResetButtonMappingsSig)(&ResetButtonMappings), trailingNopCount: 75);
	}
}