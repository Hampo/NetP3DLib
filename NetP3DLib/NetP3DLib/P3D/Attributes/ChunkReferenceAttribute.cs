using System;

namespace NetP3DLib.P3D.Attributes;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = true, Inherited = true)]
public class ChunkReferenceAttribute : Attribute
{
	public Type[] ChunkTypes { get; }

	public Type? ScopeChunkType { get; set; }

	public string? ScopeReferenceProperty { get; set; }

	public ChunkReferenceAttribute(params Type[] chunkTypes)
	{
		if (chunkTypes == null)
			throw new ArgumentNullException(nameof(chunkTypes));

		if (chunkTypes.Length == 0)
			throw new ArgumentNullException("At least one chunk type must be specified.", nameof(chunkTypes));

		foreach (var chunkType in chunkTypes)
			if (chunkType == null || !typeof(NamedChunk).IsAssignableFrom(chunkType))
				throw new ArgumentException($"{chunkType?.Name ?? "Null"} must inherit from {nameof(NamedChunk)}.", nameof(chunkTypes));

		ChunkTypes = chunkTypes;
	}
}
