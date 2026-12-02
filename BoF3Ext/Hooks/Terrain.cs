using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static unsafe partial class Terrain {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static ushort AllocateTerrainSlotHook() {
		var index = BoF3.Terrain.FreeSlotIndex;

		if (index == 0)
			return 0;

		var slot = TerrainManager.Instance.TerrainFreeSlots[index];

		BoF3.Terrain.FreeSlotIndex = (ushort)((index + 1) & (TerrainManager.TERRAIN_SLOT_COUNT - 1));

		return slot;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int FreeTerrainSlotHook(short slot)
		=> TerrainManager.Instance.FreeTerrainSlot(slot);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int ScrollTerrainColumnsBackHook() {
		var cacheColumn = BoF3.Terrain.CacheColumn;

		var row = (int)BoF3.Terrain.CacheRow;
		var result = 0;

		for (var i = 0; i < TerrainManager.TERRAIN_CACHE_ROWS; i++) {
			row = WrapTerrainCacheIndex(row + 1, TerrainManager.TERRAIN_CACHE_ROWS);

			ref var cell = ref GetTerrainCell(row, cacheColumn);

			TerrainManager.Instance.ReleaseTerrainCell(ref cell);

			result = PopulateTerrainCell(i, -1, ref cell);
		}

		BoF3.Terrain.CacheColumn = (short)WrapTerrainCacheIndex(cacheColumn - 1, TerrainManager.TERRAIN_CACHE_COLUMNS);

		BoF3.Terrain.CacheOriginX--;
		BoF3.Terrain.CacheOriginY++;

		return result;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int ScrollTerrainColumnsForwardHook() {
		var cacheColumn = BoF3.Terrain.CacheColumn;

		var col = WrapTerrainCacheIndex(cacheColumn + 1, TerrainManager.TERRAIN_CACHE_COLUMNS);
		var row = (int)BoF3.Terrain.CacheRow;
		var result = 0;

		for (var i = 0; i < TerrainManager.TERRAIN_CACHE_ROWS; i++) {
			row = WrapTerrainCacheIndex(row + 1, TerrainManager.TERRAIN_CACHE_ROWS);

			ref var cell = ref GetTerrainCell(row, col);

			TerrainManager.Instance.ReleaseTerrainCell(ref cell);
			result = PopulateTerrainCell(i, (int)TerrainManager.TERRAIN_CACHE_COLUMNS, ref cell);
		}

		BoF3.Terrain.CacheOriginX++;
		BoF3.Terrain.CacheOriginY--;

		BoF3.Terrain.CacheColumn = (short)col;

		return result;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int RefreshTerrainCacheHook() {
		var cacheColumn = BoF3.Terrain.CacheColumn;

		var row = (int)BoF3.Terrain.CacheRow;

		for (var i = 0; i < TerrainManager.TERRAIN_CACHE_ROWS; i++) {
			row = WrapTerrainCacheIndex(row + 1, TerrainManager.TERRAIN_CACHE_ROWS);

			var col = (int)cacheColumn;

			for (var j = 0; j < TerrainManager.TERRAIN_CACHE_COLUMNS; j++) {
				col = WrapTerrainCacheIndex(col + 1, TerrainManager.TERRAIN_CACHE_COLUMNS);

				PopulateTerrainCell(i, j, ref GetTerrainCell(row, col));
			}
		}

		return PopulateTerrainObjects();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int InitialiseTerrainHook() {
		var cameraX = BoF3.Terrain.CameraX;
		var cameraY = BoF3.Terrain.CameraY;
		ref var header = ref BoF3.Terrain.Header;
		ref var rotation = ref BoF3.Terrain.CameraRotation;

		BoF3.Render.SetGeomScreen(1000);
		BoF3.Render.SetGeomOffset(160, 120);
		BoF3.Terrain.SetTerrainBackgroundColour(120, 120, 120);

		var manager = TerrainManager.Instance;
		var prims = manager.TerrainPrims;

		manager.InitialiseTerrainPrims();

		rotation.Vx = -682;
		rotation.Vy = 0;
		rotation.Vz = 512;
		BoF3.Terrain.PreviousCameraRotation = rotation;

		BoF3.Terrain.PositionX = 0x7FFF - (cameraX >> 8);
		BoF3.Terrain.PositionY = 0x8000 - (cameraY >> 8);

		for (var frame = 0; frame < 2; frame++) {
			ref var prim = ref prims[0][frame];

			prim.Vert1.X = prim.Vert1.Y = 0f;
			prim.Vert2.X = prim.Vert2.Y = 0f;
			prim.Vert3.X = prim.Vert3.Y = 0f;
			prim.Vert4.X = prim.Vert4.Y = 0f;
		}

		BoF3.Terrain.CameraDepthOffset = 0;
		BoF3.Terrain.CameraTranslationOffsetY = 0;
		BoF3.Terrain.CameraTranslationOffsetX = 0;

		SetTerrainCacheOrigin();

		short height = 0;

		if ((BoF3.Terrain.AreaFlags & 8) == 0)
			height = BoF3.Terrain.GetTerrainHeight(cameraX, cameraY);

		BoF3.Terrain.PositionZ = height;

		BoF3.Terrain.BackgroundDrawFlags = (byte)(BoF3.Terrain.AreaFlags << 7);
		BoF3.Terrain.TerrainSortEntryCount = 0;

		var rowOffset = header.TerrainRowOffset;

		BoF3.Terrain.RowOffset = rowOffset != 0 ? rowOffset : (short)(-2 * height);
		BoF3.Terrain.ColumnOffset = 0;

		BoF3.Terrain.CameraPanStep = 0;
		BoF3.Terrain.CameraHeightDelta = 0;
		BoF3.Terrain.ApplyHeightAdjustments = false;
		BoF3.Terrain.WalkMap = (byte*)Unsafe.AsPointer(ref header) + 4 * header.WalkMapOffset;
		*(byte*)0x905E20 = 0;
		BoF3.Render.TerrainRefreshCounter = 3;

		ResetTerrainCache();

		BoF3.Terrain.UpdateTerrainTextureMap();
		BoF3.Terrain.InitialiseTerrainObjects();

		return PopulateTerrainObjects();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int ResetTerrainHook() {
		ref var header = ref BoF3.Terrain.Header;

		TerrainManager.Instance.ResetTerrainSlotMetadata();

		BoF3.Terrain.PositionX = 0x7FFF - (BoF3.Terrain.CameraX >> 8);
		BoF3.Terrain.PositionY = 0x8000 - (BoF3.Terrain.CameraY >> 8);
		BoF3.Terrain.TerrainSortEntryCount = 0;
		SetTerrainCacheOrigin();

		var initialRowOffset = header.TerrainRowOffset;

		BoF3.Terrain.RowOffset = initialRowOffset != 0 ? initialRowOffset : (short)(-2 * BoF3.Terrain.PositionZ);
		BoF3.Terrain.ColumnOffset = (short)0;

		while (BoF3.Terrain.RowOffset >= 512) {
			ScrollTerrainRowsForward();
			BoF3.Terrain.RowOffset -= 512;
		}

		while (BoF3.Terrain.RowOffset <= -512) {
			ScrollTerrainRowsBack();
			BoF3.Terrain.RowOffset += 512;
		}

		BoF3.Terrain.CameraPanStep = 0;
		BoF3.Terrain.CameraHeightDelta = 0;
		BoF3.Terrain.ApplyHeightAdjustments = false;
		BoF3.Render.TerrainRefreshCounter = 3;

		ResetTerrainCache();
		BoF3.Terrain.UpdateTerrainTextureMap();

		return BoF3.Terrain.InitialiseTerrainObjects();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int ScrollTerrainRowsBackHook()
		=> ScrollTerrainRowsBack();

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static short ScrollTerrainRowsForwardHook()
		=> ScrollTerrainRowsForward();

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int PopulateTerrainObjectsHook()
		=> PopulateTerrainObjects();


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static short ReleaseTerrainCellHook(nint cell)
		=> TerrainManager.Instance.ReleaseTerrainCell(ref Unsafe.AsRef<BoF3.Terrain.TerrainCell>((void*)cell));

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int GetTerrainSlotHook(int x, int y)
		=> TerrainManager.Instance.GetTerrainSlot(x, y);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static nint GetTerrainPrimHook(int x, int y) {
		var manager = TerrainManager.Instance;
		var slot = manager.GetTerrainSlot(x, y);

		return slot == 0 ? 0 : (nint)Unsafe.AsPointer(ref manager.TerrainPrims[slot][BoF3.Render.CurrentEnvIndex]);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void ApplyTerrainOverlayAtCellHook(nint command, int x, int y) {
		var slot = TerrainManager.Instance.GetTerrainSlot(x, y);

		if (slot != 0)
			BoF3.Terrain.ApplyTerrainOverlay((int)(*(uint*)command >> 24) - 16, slot);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static byte GetTerrainObjectConditionHook(short x, short y) {
		ref var header = ref BoF3.Terrain.Header;
		var commands = TerrainManager.Instance.GetTerrainObjectCommands(x, y);

		for (var i = 0; i < commands.Length; i += (byte)(commands[i] >> 16)) {
			if ((commands[i] & 0xFF000000) is 0x23000000 or 0x24000000 or 0x25000000) {
				var condition = (uint*)Unsafe.AsPointer(ref header) + header.ConditionalChangesOffset + (ushort)commands[i];

				if ((*condition & 0xF000) == 0x8000)
					return (byte)(*condition & 1);
			}
		}

		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static byte SetTerrainObjectConditionHook(short x, short y)
		=> SetTerrainObjectCondition(x, y, true);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static byte ClearTerrainObjectConditionHook(short x, short y)
		=> SetTerrainObjectCondition(x, y, false);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static short ClearTerrainCellHook(short x, short y) {
		ref var header = ref BoF3.Terrain.Header;
		var manager = TerrainManager.Instance;

		BoF3.Terrain.WalkMap[x + y * header.Width] = 0;

		var relativeX = (short)(x + 1 - BoF3.Terrain.CacheOriginX);
		var relativeY = (short)(y - BoF3.Terrain.CacheOriginY);

		if (!manager.TryGetCacheIndex(relativeX, relativeY, out var index))
			return (short)((uint)(relativeX + relativeY) >= TerrainManager.TERRAIN_CACHE_ROWS ? 1 : relativeX - relativeY);

		var offset = manager.TerrainObjectCells[index];

		if (offset == 0)
			return 0;

		var result = header.TerrainObjectsOffset + offset;
		var commands = manager.GetTerrainObjectCommands(index);

		for (var i = 0; i < commands.Length; i += result) {
			if ((commands[i] & 0xFF000000) is 0x03000000 or 0x09000000 or 0x27000000)
				commands[i] = (commands[i] & 0x00FFFFFF) | 0x30000000;

			result = (byte)(commands[i] >> 16);
		}

		return (short)result;
	}


	static byte SetTerrainObjectCondition(short x, short y, bool enabled) {
		ref var header = ref BoF3.Terrain.Header;
		var commands = TerrainManager.Instance.GetTerrainObjectCommands(x, y);
		byte result = 0;

		for (var i = 0; i < commands.Length; i += (byte)(commands[i] >> 16)) {
			if ((commands[i] & 0xFF000000) != 0x23000000)
				continue;

			commands[i] = (commands[i] & 0x00FFFFFF) | 0x24000000;

			var condition = (uint*)Unsafe.AsPointer(ref header) + header.ConditionalChangesOffset + (ushort)commands[i];

			if ((*condition & 0xF001) == (enabled ? 0x8000u : 0x8001u)) {
				*condition = enabled ? *condition | 1u : *condition & ~1u;
				result = 1;
			}
		}

		return result;
	}

	static int WrapTerrainCacheIndex(int index, int size) {
		index %= size;

		return index < 0 ? index + size : index;
	}

	static ref BoF3.Terrain.TerrainCell GetTerrainCell(int row, int column)
		=> ref TerrainManager.Instance.TerrainCells[row * TerrainManager.TERRAIN_CACHE_COLUMNS + column];

	static void SetTerrainCacheOrigin() {
		var offset = (TerrainManager.TERRAIN_CACHE_COLUMNS - 28) / 2;

		BoF3.Terrain.CacheOriginX = (short)((BoF3.Terrain.CameraX >> 16) - 24 - offset);
		BoF3.Terrain.CacheOriginY = (short)((BoF3.Terrain.CameraY >> 16) + 3 + offset);
	}

	static void ResetTerrainCache() {
		for (var row = 0; row < TerrainManager.TERRAIN_CACHE_ROWS; row++) {
			for (var col = 0; col < TerrainManager.TERRAIN_CACHE_COLUMNS; col++) {
				ref var cell = ref GetTerrainCell(row, col);

				cell.SlotAndFlags = 0;
				PopulateTerrainCell(row, col, ref cell);
			}
		}

		var freeSlots = TerrainManager.Instance.TerrainFreeSlots;

		for (var i = 0; i < TerrainManager.TERRAIN_SLOT_COUNT; i++)
			freeSlots[i] = (ushort)i;

		BoF3.Terrain.FreeSlotIndex = 1;
		BoF3.Terrain.CacheColumn = TerrainManager.TERRAIN_CACHE_COLUMNS - 1;
		BoF3.Terrain.CacheRow = TerrainManager.TERRAIN_CACHE_ROWS - 1;
	}

	static int PopulateTerrainCell(int row, int column, ref BoF3.Terrain.TerrainCell cell) {
		ref var header = ref BoF3.Terrain.Header;

		var x = (row + 1) / 2 + column + BoF3.Terrain.CacheOriginX;
		var y = row / 2 - column + BoF3.Terrain.CacheOriginY;
		var width = header.Width;
		var height = header.Height;
		var tileMapOffset = header.TileMapOffset;

		if (x > 0 && x < width - 1 && y > 0 && y < height - 1
			&& ((ushort*)Unsafe.AsPointer(ref header))[tileMapOffset * 2 + y * width + x] != 0) {
			cell.X = (byte)x;
			cell.Y = (byte)y;

			return y;
		}

		cell.X = 0;
		cell.Y = 0;

		return (int)Unsafe.AsPointer(ref cell);
	}

	static int ScrollTerrainRowsBack() {
		var cacheColumn = BoF3.Terrain.CacheColumn;

		for (var i = 0; i < 2; i++) {
			var col = (int)cacheColumn;

			for (var j = 0; j < TerrainManager.TERRAIN_CACHE_COLUMNS; j++) {
				col = WrapTerrainCacheIndex(col + 1, TerrainManager.TERRAIN_CACHE_COLUMNS);

				ref var cell = ref GetTerrainCell(BoF3.Terrain.CacheRow, col);

				TerrainManager.Instance.ReleaseTerrainCell(ref cell);
				PopulateTerrainCell((i == 0 ? 1 : 0) - 3, j, ref cell);
			}

			BoF3.Terrain.CacheRow = (short)WrapTerrainCacheIndex(
				BoF3.Terrain.CacheRow - 1,
				TerrainManager.TERRAIN_CACHE_ROWS
			);
		}

		BoF3.Terrain.CacheOriginX--;
		BoF3.Terrain.CacheOriginY--;

		return 2;
	}

	static short ScrollTerrainRowsForward() {
		var cacheColumn = BoF3.Terrain.CacheColumn;

		for (var i = 0; i < 2; i++) {
			var row = WrapTerrainCacheIndex(BoF3.Terrain.CacheRow + 1, TerrainManager.TERRAIN_CACHE_ROWS);
			var col = (int)cacheColumn;

			for (var j = 0; j < TerrainManager.TERRAIN_CACHE_COLUMNS; j++) {
				col = WrapTerrainCacheIndex(col + 1, TerrainManager.TERRAIN_CACHE_COLUMNS);

				ref var cell = ref GetTerrainCell(row, col);

				TerrainManager.Instance.ReleaseTerrainCell(ref cell);
				PopulateTerrainCell(i + (int)TerrainManager.TERRAIN_CACHE_ROWS, j, ref cell);
			}

			BoF3.Terrain.CacheRow = (short)row;
		}

		BoF3.Terrain.CacheOriginX++;
		BoF3.Terrain.CacheOriginY++;

		return BoF3.Terrain.CacheRow;
	}

	static int PopulateTerrainObjects() {
		ref var header = ref BoF3.Terrain.Header;
		var originX = BoF3.Terrain.CacheOriginX;
		var originY = BoF3.Terrain.CacheOriginY;
		var cacheRow = BoF3.Terrain.CacheRow;
		var cacheColumn = BoF3.Terrain.CacheColumn;

		var terrainObjectCells = TerrainManager.Instance.TerrainObjectCells;

		terrainObjectCells.Clear();

		var records = (uint*)Unsafe.AsPointer(ref header) + header.TerrainObjectsOffset;
		var record = records;

		while (*record != 0) {
			var x = (int)((*record >> 8) & 0xFF) - originX;
			var y = (int)(*record & 0xFF) - originY;
			var row = x + y;
			var col = x - y;

			if ((uint)row < TerrainManager.TERRAIN_CACHE_ROWS && (uint)col < TerrainManager.TERRAIN_CACHE_COLUMNS * 2) {
				row = WrapTerrainCacheIndex(row + cacheRow + 1, TerrainManager.TERRAIN_CACHE_ROWS);
				col = WrapTerrainCacheIndex(col / 2 + cacheColumn + 1, TerrainManager.TERRAIN_CACHE_COLUMNS);

				terrainObjectCells[row * TerrainManager.TERRAIN_CACHE_COLUMNS + col] = (ushort)(record - records + 1);
			}

			record += *record >> 16;
		}

		return 0;
	}


	public static void Enable() {
		BoF3.Terrain.HookReleaseTerrainCell(&ReleaseTerrainCellHook);
		BoF3.Terrain.HookGetTerrainSlot(&GetTerrainSlotHook);
		BoF3.Terrain.HookGetTerrainPrim(&GetTerrainPrimHook);
		BoF3.Terrain.HookApplyTerrainOverlayAtCell(&ApplyTerrainOverlayAtCellHook);
		BoF3.Terrain.HookGetTerrainObjectCondition(&GetTerrainObjectConditionHook);
		BoF3.Terrain.HookSetTerrainObjectCondition(&SetTerrainObjectConditionHook);
		BoF3.Terrain.HookClearTerrainObjectCondition(&ClearTerrainObjectConditionHook);
		BoF3.Terrain.HookClearTerrainCell(&ClearTerrainCellHook);
		BoF3.Terrain.HookAllocateTerrainSlot(&AllocateTerrainSlotHook);
		BoF3.Terrain.HookFreeTerrainSlot(&FreeTerrainSlotHook);
		BoF3.Terrain.HookScrollTerrainColumnsBack(&ScrollTerrainColumnsBackHook);
		BoF3.Terrain.HookScrollTerrainColumnsForward(&ScrollTerrainColumnsForwardHook);
		BoF3.Terrain.HookScrollTerrainRowsBack(&ScrollTerrainRowsBackHook);
		BoF3.Terrain.HookScrollTerrainRowsForward(&ScrollTerrainRowsForwardHook);
		BoF3.Terrain.HookPopulateTerrainObjects(&PopulateTerrainObjectsHook);
		BoF3.Terrain.HookRefreshTerrainCache(&RefreshTerrainCacheHook);
		BoF3.Terrain.HookInitialiseTerrain(&InitialiseTerrainHook);
		BoF3.Terrain.HookResetTerrain(&ResetTerrainHook);
	}
}