using NetP3DLib.P3D.Attributes;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace NetP3DLib.P3D.Extensions;

public static class PropertyInfoExtensions
{
	private static readonly ConditionalWeakTable<PropertyInfo, ChunkReferenceAttribute[]> ChunkReferenceAttributeCache = new();
	private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, PropertyInfo>> ScopePropertyCache = new();

	public static IReadOnlyList<NamedChunk>? GetPossibleReferencedChunks(this PropertyInfo propertyInfo, Chunk? chunk, object? owner)
	{
		if (propertyInfo == null)
			throw new ArgumentNullException(nameof(propertyInfo));

		if (chunk == null)
			return null;

		if (owner == null)
			return null;

		var attributes = GetAttributes(propertyInfo);

		List<NamedChunk>? chunks = null;
		Type? ownerType = null;

		foreach (var attribute in attributes)
		{
			if (attribute.ScopeChunkType == null)
			{
				foreach (var chunkType in attribute.ChunkTypes)
					AddNamedChunks(ref chunks, chunk.GetChunksOfTypeInParentHierarchy(chunkType));

				continue;
			}

			ownerType ??= owner.GetType();

			var scope = GetScopeChunk(chunk, owner, ownerType, attribute);
			if (scope == null)
				continue;

			foreach (var chunkType in attribute.ChunkTypes)
				AddNamedChunks(ref chunks, scope.GetChunksOfType(chunkType));
		}

		return chunks;
	}

	public static NamedChunk? GetReferencedChunk(this PropertyInfo propertyInfo, Chunk? chunk, object? owner, int index = 0)
	{
		if (propertyInfo == null)
			throw new ArgumentNullException(nameof(propertyInfo));

		if (chunk == null)
			return null;

		if (owner == null)
			return null;

		if (index < 0)
			throw new ArgumentOutOfRangeException(nameof(index));

		var value = propertyInfo.GetValue(owner);
		if (value == null)
			return null;

		var chunkName = GetChunkNameAtIndex(value, index);
		if (string.IsNullOrEmpty(chunkName))
			return null;

		return FindReferencedChunk(chunk, owner, owner.GetType(), GetAttributes(propertyInfo), chunkName!);
	}

	public static IReadOnlyList<NamedChunk?>? GetReferencedChunks(this PropertyInfo propertyInfo, Chunk? chunk, object? owner)
	{
		if (propertyInfo == null)
			throw new ArgumentNullException(nameof(propertyInfo));

		if (chunk == null || owner == null)
			return null;

		var value = propertyInfo.GetValue(owner);
		if (value == null)
			return null;

		IEnumerable<string> names = value switch
		{
			string name => [ name ],
			IEnumerable<string> collection => collection,
			_ => throw new InvalidOperationException($"{propertyInfo.Name} must be a string or implement IEnumerable<string>.")
		};

		var attributes = GetAttributes(propertyInfo);
		var ownerType = owner.GetType();

		var referencedChunks = new List<NamedChunk?>();

		foreach (var name in names)
		{
			if (string.IsNullOrEmpty(name))
			{
				referencedChunks.Add(null);
				continue;
			}

			referencedChunks.Add(FindReferencedChunk(chunk, owner, ownerType, attributes, name));
		}

		return referencedChunks;
	}

	private static string? GetChunkNameAtIndex(object value, int index)
	{
		if (value is string name)
		{
			if (index != 0)
				throw new ArgumentOutOfRangeException(nameof(index), "A string property only supports index 0.");

			return name;
		}

		if (value is not IEnumerable<string> names)
			throw new InvalidOperationException("The property must be a string or implement IEnumerable<string>.");

		if (names is IList<string> list)
			return list[index];

		using var enumerator = names.GetEnumerator();

		for (int i = 0; i <= index; i++)
		{
			if (!enumerator.MoveNext())
				throw new ArgumentOutOfRangeException(nameof(index));
		}

		return enumerator.Current;
	}

	private static NamedChunk? FindReferencedChunk(Chunk chunk, object owner, Type ownerType, ChunkReferenceAttribute[] attributes, string chunkName)
	{
		foreach (var attribute in attributes)
		{
			if (attribute.ScopeChunkType == null)
			{
				foreach (var chunkType in attribute.ChunkTypes)
				{
					if (chunk.FindNamedChunkInParentHierarchy(chunkType, chunkName) is { } namedChunk)
						return namedChunk;
				}

				continue;
			}

			var scope = GetScopeChunk(chunk, owner, ownerType, attribute);
			if (scope == null)
				continue;

			foreach (var chunkType in attribute.ChunkTypes)
			{
				if (scope.GetFirstChunkOfType(chunkType, chunkName) is { } namedChunk)
					return namedChunk;
			}
		}

		return null;
	}

	private static ChunkReferenceAttribute[] GetAttributes(PropertyInfo propertyInfo) => ChunkReferenceAttributeCache.GetValue(propertyInfo, static member => [.. member.GetCustomAttributes<ChunkReferenceAttribute>()]);

	private static Chunk? GetScopeChunk(Chunk chunk, object owner, Type ownerType, ChunkReferenceAttribute attribute)
	{
		if (string.IsNullOrEmpty(attribute.ScopeReferenceProperty))
			throw new InvalidOperationException("A scope reference property must be specified when a scope chunk type is specified.");

		var property = GetScopeProperty(ownerType, attribute.ScopeReferenceProperty!);

		var scopeName = property.GetValue(owner) as string;

		if (string.IsNullOrEmpty(scopeName))
			return null;

		return chunk.FindNamedChunkInParentHierarchy(attribute.ScopeChunkType!, scopeName!);
	}

	private static PropertyInfo GetScopeProperty(Type ownerType, string propertyName)
	{
		var properties = ScopePropertyCache.GetValue(ownerType, static _ => new ConcurrentDictionary<string, PropertyInfo>());

		if (properties.TryGetValue(propertyName, out var cachedProperty))
			return cachedProperty;

		var property = ownerType.GetProperty(propertyName) ?? throw new InvalidOperationException($"Property \"{propertyName}\" was not found on {ownerType.Name}.");

		return properties.GetOrAdd(propertyName, property);
	}

	private static void AddNamedChunks(ref List<NamedChunk>? destination, IReadOnlyList<Chunk> source)
	{
		var count = source.Count;

		if (count == 0)
			return;

		if (destination == null)
		{
			destination = new(count);
		}
		else
		{
			var requiredCapacity = destination.Count + count;

			if (destination.Capacity < requiredCapacity)
			{
				var newCapacity = destination.Capacity <= int.MaxValue / 2 ? destination.Capacity * 2 : int.MaxValue;

				destination.Capacity = Math.Max(requiredCapacity, newCapacity);
			}
		}

		for (var i = 0; i < source.Count; i++)
			destination.Add((NamedChunk)source[i]);
	}
}
