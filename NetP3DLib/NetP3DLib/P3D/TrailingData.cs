namespace NetP3DLib.P3D;

public sealed record TrailingData
{
	public Chunk? ParentChunk { get; }
	public long Offset { get; }
	public byte[] Data { get; }


	public TrailingData(Chunk? parentChunk, long offset, byte[] data)
	{
		ParentChunk = parentChunk;
		Offset = offset;
		Data = data;
	}
}
