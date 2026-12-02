
namespace BoF3;


public unsafe readonly struct GameString(byte* pointer) {
	public readonly byte* Pointer = pointer;

	public override string ToString()
		=> new((sbyte*)Pointer);
}