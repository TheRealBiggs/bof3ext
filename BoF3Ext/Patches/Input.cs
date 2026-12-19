using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe ResetButtonMappingsSig = delegate* unmanaged[Cdecl]<void>;
using unsafe WoodChoppingInputFixSig = delegate* unmanaged[Cdecl]<int>;

namespace BoF3Ext.Patches;


static partial class Input {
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


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int WoodChoppingInputFix() {
		var action = BoF3.Input.CurrentButtonMappings[(int)BoF3.Input.ButtonMappingId.Action];

		return (BoF3.Input.PressedButtons & action) != 0 ? 1 : 0;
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

		ProtectedMemory.WriteCall(0x53AED7, (WoodChoppingInputFixSig)(&WoodChoppingInputFix));
		ProtectedMemory.Write<byte>(0x53AEDC, [0x85, 0xC0, 0x0F, 0x84, 0xE9, 0x01, 0x00, 0x00, 0xB9, 0x40, 0x00, 0x00, 0x00]);

		ProtectedMemory.WriteCall(0x460FDE, (ResetButtonMappingsSig)(&ResetButtonMappings), trailingNopCount: 49);
		ProtectedMemory.WriteCall(0x588629, (ResetButtonMappingsSig)(&ResetButtonMappings), trailingNopCount: 75);

		ApplyFishingInputPatches();
	}
}