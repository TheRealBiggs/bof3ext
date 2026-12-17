using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe DrawCenteredTextSig = delegate* unmanaged[Cdecl]<short, short, uint, byte, BoF3.GameString, nint>;
using unsafe BattleResultsConfirmPressedSig = delegate* unmanaged[Cdecl]<int>;
using unsafe BattleResultsConfirmHeldSig = delegate* unmanaged[Cdecl]<int>;

namespace BoF3Ext.Patches;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int BattleResultsConfirmPressed() {
		var confirm = BoF3.Input.CurrentButtonMappings[(int)BoF3.Input.ButtonMappingId.Confirm];

		return (BoF3.Input.PressedButtons & confirm) != 0 ? 1 : 0;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int BattleResultsConfirmHeld() {
		var confirm = BoF3.Input.CurrentButtonMappings[(int)BoF3.Input.ButtonMappingId.Confirm];

		return (BoF3.Input.HeldButtons & confirm) != 0 ? 1 : 0;
	}


	static unsafe void ApplyBattleGuiPatches() {
		// Slow down battle results window
		ProtectedMemory.Nop(0x431A90, 10);
		ProtectedMemory.Nop(0x432050, 10);

		ProtectedMemory.WriteCall(0x431529, (BattleResultsConfirmPressedSig)(&BattleResultsConfirmPressed));
		ProtectedMemory.Write<byte>(0x43152E, [0x85, 0xC0, 0x90]);

		ProtectedMemory.WriteCall(0x431D8A, (BattleResultsConfirmPressedSig)(&BattleResultsConfirmPressed));
		ProtectedMemory.Write<byte>(0x431D8F, [0x85, 0xC0, 0x90]);

		ProtectedMemory.WriteCall(0x431C13, (BattleResultsConfirmPressedSig)(&BattleResultsConfirmPressed));
		ProtectedMemory.Write<byte>(0x431C18, [0x85, 0xC0]);

		ProtectedMemory.WriteCall(0x431AB0, (BattleResultsConfirmHeldSig)(&BattleResultsConfirmHeld));
		ProtectedMemory.Write<byte>(0x431AB5, [0x85, 0xC0, 0x90]);

		ProtectedMemory.WriteCall(0x432070, (BattleResultsConfirmHeldSig)(&BattleResultsConfirmHeld));
		ProtectedMemory.Write<byte>(0x432075, [0x85, 0xC0, 0x90]);

		ProtectedMemory.WriteCall(0x4320F1, (BattleResultsConfirmPressedSig)(&BattleResultsConfirmPressed));

		var diff = ConfigManager.Instance.HalfRenderWidthDiff;
		var positions = BoF3.Gui.EnemyBattlePanelPositions;

		positions[0].x += (ushort)diff;
		positions[3].x += (ushort)diff;

		// Fix text centering for category in battle inventory window
		ProtectedMemory.WriteCall(0x59CF7F, (DrawCenteredTextSig)(&DrawCenteredText_Sub2));

		// Fix text centering for category in battle skill window
		ProtectedMemory.WriteCall(0x59D450, (DrawCenteredTextSig)(&DrawCenteredText_Sub2));
	}
}