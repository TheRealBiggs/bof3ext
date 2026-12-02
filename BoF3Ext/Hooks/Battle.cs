using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Battle {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void StartUseSkillHook() {
		BoF3.Battle.OriginalStartUseSkill();

		if (BoF3.Battle.CurrentActionId != 151) {
			TextManager.Instance.TryGetSkillName(BoF3.Battle.CurrentActionId, out var name);

			Span<byte> buffer = BoF3.Text.TextParameterBuffers[14];
			Span<byte> nameSpan = new(name.GameString.Pointer, name.ByteCount + 1);

			nameSpan.CopyTo(buffer);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadEnemyBattleDataHook(byte slot, byte index) {
		ref var enemy = ref BoF3.Battle.EnemyBattleDatas[slot];
		var areaId = BoF3.World.CurrentAreaId;

		BoF3.Battle.OriginalLoadEnemyBattleData(slot, index);

		if (TextManager.Instance.TryGetEnemyName(areaId, index, out var name)) {
			Unsafe.WriteUnaligned(ref enemy.Name[0], 0x600DBEEFu);
			Unsafe.WriteUnaligned(ref enemy.Name[4], (nuint)name.GameString.Pointer);
		}
	}


	public static unsafe void Enable() {
		BoF3.Battle.HookStartUseSkill(&StartUseSkillHook);
		BoF3.Battle.HookLoadEnemyBattleData(&LoadEnemyBattleDataHook);
	}
}