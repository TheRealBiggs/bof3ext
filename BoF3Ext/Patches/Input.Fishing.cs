using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe GetFishingButtonsSig = delegate* unmanaged[Cdecl]<int>;

namespace BoF3Ext.Patches;


static partial class Input {
	static BoF3.Input.Buttons RemapFishingButtons(BoF3.Input.Buttons buttons) {
		var mappings = BoF3.Input.CurrentButtonMappings;
		var confirm = mappings[(int)BoF3.Input.ButtonMappingId.Confirm];
		var cancel = mappings[(int)BoF3.Input.ButtonMappingId.Cancel];
		var menu = mappings[(int)BoF3.Input.ButtonMappingId.Menu];
		var result = buttons & ~(confirm | cancel | menu
			| BoF3.Input.Buttons.Circle | BoF3.Input.Buttons.Cross | BoF3.Input.Buttons.Triangle);

		if ((buttons & confirm) != 0)
			result |= BoF3.Input.Buttons.Circle;

		if ((buttons & cancel) != 0)
			result |= BoF3.Input.Buttons.Cross;

		if ((buttons & menu) != 0)
			result |= BoF3.Input.Buttons.Triangle;

		return result;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int GetFishingPressedButtons() {
		return (int)RemapFishingButtons(BoF3.Input.PressedButtons);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int GetFishingHeldButtons() {
		return (int)RemapFishingButtons(BoF3.Input.HeldButtons);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int GetFishingConfirmState() {
		var confirm = BoF3.Input.CurrentButtonMappings[(int)BoF3.Input.ButtonMappingId.Confirm];
		var held = (BoF3.Input.HeldButtons & confirm) != 0;
		var pressed = (BoF3.Input.PressedButtons & confirm) != 0;

		return (held ? 1 : 0) | (pressed ? 2 : 0);
	}


	static unsafe void ApplyFishingInputPatches() {
		ReadOnlySpan<nuint> PRESSED_BUTTON_READS = [
			0x528A90, 0x528CD9, 0x528D01, 0x529EDC, 0x52A00C, 0x52B46A
		];

		foreach (var address in PRESSED_BUTTON_READS)
			ProtectedMemory.WriteCall(address, (GetFishingButtonsSig)(&GetFishingPressedButtons));

		ProtectedMemory.WriteCall(0x52B330, (GetFishingButtonsSig)(&GetFishingPressedButtons), trailingNopCount: 1);

		ProtectedMemory.WriteCall(0x529321, (GetFishingButtonsSig)(&GetFishingHeldButtons));
		ProtectedMemory.WriteCall(0x529671, (GetFishingButtonsSig)(&GetFishingHeldButtons));

		ProtectedMemory.WriteCall(0x52909D, (GetFishingButtonsSig)(&GetFishingPressedButtons));
		ProtectedMemory.Write<byte>(0x5290A2, [0xA8, 0x20]);

		ProtectedMemory.WriteCall(0x5291F3, (GetFishingButtonsSig)(&GetFishingPressedButtons));
		ProtectedMemory.Write<byte>(0x5291F8, [0xA8, 0x40]);

		ProtectedMemory.WriteCall(0x529AE0, (GetFishingButtonsSig)(&GetFishingPressedButtons));
		ProtectedMemory.Write<byte>(0x529AE5, [0xA8, 0x20]);

		ProtectedMemory.WriteCall(0x529CD6, (GetFishingButtonsSig)(&GetFishingPressedButtons));
		ProtectedMemory.Write<byte>(0x529CDB, [0xA8, 0x60]);

		ProtectedMemory.WriteCall(0x5296F9, (GetFishingButtonsSig)(&GetFishingConfirmState));
		ProtectedMemory.Write<byte>(0x5296FE, [0x89, 0xC1, 0xA8, 0x02]);
		ProtectedMemory.Write<byte>(0x52974A, [0xF6, 0xC1, 0x01, 0x90, 0x90, 0x90]);

		ProtectedMemory.WriteCall(0x5297BE, (GetFishingButtonsSig)(&GetFishingConfirmState));
		ProtectedMemory.Write<byte>(0x5297C3, [0xA8, 0x01, 0x74, 0x5B, 0xA8, 0x02, 0x90]);

		ProtectedMemory.WriteCall(0x52AF8C, (GetFishingButtonsSig)(&GetFishingHeldButtons));
		ProtectedMemory.Write<byte>(0x52AF91, [0xA8, 0x40]);
		ProtectedMemory.Nop(0x52AF93, 6);
	}
}
