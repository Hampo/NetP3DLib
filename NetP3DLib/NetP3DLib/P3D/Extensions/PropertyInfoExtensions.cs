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

		var attributes = ChunkReferenceAttributeCache.GetValue(propertyInfo, static member => [.. member.GetCustomAttributes<ChunkReferenceAttribute>()]);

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

			if (string.IsNullOrEmpty(attribute.ScopeReferenceProperty))
				throw new InvalidOperationException("A scope reference property must be specified when a scope chunk type is specified.");

			ownerType ??= owner.GetType();

			var property = GetScopeProperty(ownerType, attribute.ScopeReferenceProperty!);

			var scopeName = property.GetValue(owner) as string;
			if (string.IsNullOrEmpty(scopeName))
				continue;

			var scope = chunk.FindNamedChunkInParentHierarchy(attribute.ScopeChunkType, scopeName!);
			if (scope == null)
				continue;

			foreach (var chunkType in attribute.ChunkTypes)
				AddNamedChunks(ref chunks, scope.GetChunksOfType(chunkType));
		}

		return chunks;
	}

	public static NamedChunk? GetReferencedChunk(this PropertyInfo propertyInfo, Chunk? chunk, object? owner)
	{
		if (propertyInfo == null)
			throw new ArgumentNullException(nameof(propertyInfo));

		if (chunk == null)
			return null;

		if (owner == null)
			return null;

		var chunkName = propertyInfo.GetValue(owner) as string;
		if (string.IsNullOrEmpty(chunkName))
			return null;

		var attributes = ChunkReferenceAttributeCache.GetValue(propertyInfo, static member => [.. member.GetCustomAttributes<ChunkReferenceAttribute>()]);

		Type? ownerType = null;

		foreach (var attribute in attributes)
		{
			if (attribute.ScopeChunkType == null)
			{
				foreach (var chunkType in attribute.ChunkTypes)
					if (chunk.FindNamedChunkInParentHierarchy(chunkType, chunkName!) is { } namedChunk)
						return namedChunk;

				continue;
			}

			if (string.IsNullOrEmpty(attribute.ScopeReferenceProperty))
				throw new InvalidOperationException("A scope reference property must be specified when a scope chunk type is specified.");

			ownerType ??= owner.GetType();

			var property = GetScopeProperty(ownerType, attribute.ScopeReferenceProperty!);

			var scopeName = property.GetValue(owner) as string;
			if (string.IsNullOrEmpty(scopeName))
				continue;

			var scope = chunk.FindNamedChunkInParentHierarchy(attribute.ScopeChunkType, scopeName!);
			if (scope == null)
				continue;

			foreach (var chunkType in attribute.ChunkTypes)
				if (scope.FindNamedChunkInParentHierarchy(chunkType, chunkName!) is { } namedChunk)
					return namedChunk;
		}

		return null;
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
				destination.Capacity = requiredCapacity;
		}

		for (var i = 0; i < source.Count; i++)
			destination.Add((NamedChunk)source[i]);
	}
}
