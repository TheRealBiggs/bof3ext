using System;
using System.Runtime.CompilerServices;

namespace BoF3Ext;


unsafe class TerrainManager : Singleton<TerrainManager> {
	public const int TERRAIN_SLOT_COUNT = 4096;
	public const int TERRAIN_SLOT_SIZE = 144;
	public const int TERRAIN_POOL_SIZE = TERRAIN_SLOT_COUNT * TERRAIN_SLOT_SIZE;
	public const int TERRAIN_CACHE_COLUMNS = 40;
	public const int TERRAIN_CACHE_ROWS = 56;


	public Span<BoF3.Terrain.TerrainPrim> TerrainPrims => terrainPrims;
	public Span<BoF3.Terrain.TerrainCell> TerrainCells => terrainCells;
	public Span<ushort> TerrainObjectCells => terrainObjectCells;
	public Span<ushort> TerrainFreeSlots => terrainFreeSlots;


	readonly BoF3.Terrain.TerrainPrim[] terrainPrims =
		GC.AllocateArray<BoF3.Terrain.TerrainPrim>(TERRAIN_SLOT_COUNT, pinned: true);
	readonly BoF3.Terrain.TerrainCell[] terrainCells =
		GC.AllocateArray<BoF3.Terrain.TerrainCell>(TERRAIN_CACHE_COLUMNS * TERRAIN_CACHE_ROWS, pinned: true);
	readonly ushort[] terrainObjectCells =
		GC.AllocateArray<ushort>(TERRAIN_CACHE_COLUMNS * TERRAIN_CACHE_ROWS, pinned: true);
	readonly ushort[] terrainFreeSlots = GC.AllocateArray<ushort>(TERRAIN_SLOT_COUNT, pinned: true);


	public bool IsTerrainPrim(nuint address) {
		var start = (nuint)Unsafe.AsPointer(ref terrainPrims[0]);

		return address >= start && address - start < TERRAIN_POOL_SIZE;
	}

	public bool TryGetCacheIndex(int x, int y, out int index) {
		var row = x + y;
		var col = x - y;

		index = 0;

		if ((uint)row >= TERRAIN_CACHE_ROWS || (uint)col >= TERRAIN_CACHE_COLUMNS * 2)
			return false;

		row = (row + BoF3.Terrain.CacheRow + 1) % TERRAIN_CACHE_ROWS;
		col = (col / 2 + BoF3.Terrain.CacheColumn + 1) % TERRAIN_CACHE_COLUMNS;
		index = row * TERRAIN_CACHE_COLUMNS + col;

		return true;
	}

	public int GetTerrainSlot(int x, int y) {
		return TryGetCacheIndex(x - BoF3.Terrain.CacheOriginX, y - BoF3.Terrain.CacheOriginY, out var index)
			? terrainCells[index].SlotAndFlags & 0xFFF
			: 0;
	}

	public Span<uint> GetTerrainObjectCommands(int index) {
		var offset = terrainObjectCells[index];

		if (offset == 0)
			return [];

		ref var header = ref BoF3.Terrain.Header;
		var commands = (uint*)Unsafe.AsPointer(ref header) + header.TerrainObjectsOffset + offset;

		return new(commands, (int)(commands[-1] >> 16) - 1);
	}

	public Span<uint> GetTerrainObjectCommands(short x, short y) {
		var relativeX = (short)(x - BoF3.Terrain.CacheOriginX);
		var relativeY = (short)(y - BoF3.Terrain.CacheOriginY);

		return TryGetCacheIndex(relativeX, relativeY, out var index)
			? GetTerrainObjectCommands(index)
			: [];
	}

	public int FreeTerrainSlot(short slot) {
		var index = (ushort)((BoF3.Terrain.FreeSlotIndex - 1) & (TERRAIN_SLOT_COUNT - 1));
		BoF3.Terrain.FreeSlotIndex = index;
		terrainFreeSlots[index] = (ushort)slot;

		return index;
	}

	public short ReleaseTerrainCell(ref BoF3.Terrain.TerrainCell cell) {
		var slot = cell.SlotAndFlags & 0xFFF;

		if (slot == 0)
			return 0;

		FreeTerrainSlot((short)slot);
		cell.SlotAndFlags = 0;

		ref var prim = ref terrainPrims[slot][1];
		ref var data = ref Unsafe.As<PsyQ.POLY_FT4, byte>(ref prim);
		ref var first = ref Unsafe.As<byte, ushort>(ref Unsafe.Add(ref data, 54));
		ref var second = ref Unsafe.As<byte, ushort>(ref Unsafe.Add(ref data, 70));

		if (first != 0) {
			FreeTerrainSlot((short)first);
			first = 0;
		}

		var result = (short)second;

		if (second != 0) {
			result = (short)FreeTerrainSlot((short)second);
			second = 0;
		}

		return result;
	}

	public void InitialiseTerrainPrims() {
		for (var slot = 0; slot < TERRAIN_SLOT_COUNT; slot++) {
			for (var frame = 0; frame < 2; frame++) {
				ref var prim = ref terrainPrims[slot][frame];

				prim.Value = ((byte)PsyQ.PrimType.Poly_FT4 << 2);
				prim.Vert1.Z = prim.Vert2.Z = prim.Vert3.Z = prim.Vert4.Z = 0.01f;

				ResetTerrainPrimMetadata(ref prim);
			}
		}
	}

	public void ResetTerrainSlotMetadata() {
		for (var slot = 0; slot < TERRAIN_SLOT_COUNT; slot++) {
			for (var frame = 0; frame < 2; frame++)
				ResetTerrainPrimMetadata(ref terrainPrims[slot][frame]);
		}
	}


	static void ResetTerrainPrimMetadata(ref PsyQ.POLY_FT4 prim) {
		ref var data = ref Unsafe.As<PsyQ.POLY_FT4, byte>(ref prim);

		Unsafe.WriteUnaligned(ref Unsafe.Add(ref data, 54), (ushort)0);
		Unsafe.WriteUnaligned(ref Unsafe.Add(ref data, 70), (ushort)0);
	}
}
