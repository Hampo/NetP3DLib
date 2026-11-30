using NetP3DLib.IO;
using NetP3DLib.P3D.Chunks;
using NetP3DLib.P3D.Collections;
using NetP3DLib.P3D.Comparers;
using NetP3DLib.P3D.Enums;
using NetP3DLib.P3D.Exceptions;
using NetP3DLib.P3D.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Runtime.CompilerServices;

#if DEBUG
using System.Diagnostics;
#endif

namespace NetP3DLib.P3D;

/// <summary>
/// Class <c>Chunk</c> is the base chunk used for any unknown chunks.
/// </summary>
public abstract class Chunk
{
    public static bool IncludeChunkTypeInString { get; set; } = true;
    public static bool IncludeChunkIDInString { get; set; } = true;

    /// <summary>
    /// Property <c>ID</c> is the chunk's identifier.
    /// </summary>
    [Browsable(false)]
    public uint ID { get; set; }
    /// <summary>
    /// The parent file of this chunk. If <c>null</c>, chunk is not in a file.
    /// </summary>
    [Browsable(false)]
    public P3DFile? ParentFile { get; internal set; } = null;
    /// <summary>
    /// The parent of this chunk. If <c>null</c>, either not in a hierarchy or in root of file (see <see cref="ParentFile"/>).
    /// </summary>
    [Browsable(false)]
    public Chunk? ParentChunk { get; internal set; } = null;
    /// <summary>
    /// The index in <see cref="ParentChunk"/> or <see cref="ParentFile"/>. <c>-1</c> if no parent.
    /// </summary>
    [Browsable(false)]
    public int IndexInParent { get; internal set; } = -1;
    /// <summary>
    /// Property <c>Children</c> is a collection of a chunk's children.
    /// </summary>
    [Browsable(false)]
    public ChunkCollection Children { get; internal set; }
    /// <summary>
    /// Property <c>AllChildren</c> is all the chunk's children flattened.
    /// </summary>
    [Browsable(false)]
    public ReadOnlyCollection<Chunk> AllChildren
    {
        get
        {
            var result = new List<Chunk>(Children.Count * 4);

            var stack = new Stack<Chunk>(Children.Count);
            for (int i = Children.Count - 1; i >= 0; i--)
                stack.Push(Children[i]);

            while (stack.Count > 0)
            {
                var chunk = stack.Pop();
                result.Add(chunk);

                var children = chunk.Children;
                for (int i = children.Count - 1; i >= 0; i--)
                    stack.Push(children[i]);
            }

            return result.AsReadOnly();
        }
    }

    /// <summary>
    /// Property <c>DataBytes</c> is the chunk's header data, built from the chunk's properties.
    /// <para>NOTE: This will use the system's default <see cref="Endianness"/>.</para>
    /// </summary>
    [Browsable(false)]
    public abstract byte[] DataBytes { get; }
    /// <summary>
    /// Property <c>DataLength</c> should be the number of bytes of <see cref="DataBytes"/>.
    /// <para>NOTE: This can be calculated by <see cref="DataBytes"/>.<c>Length</c>, however hardcoding is faster.</para>
    /// </summary>
    [Browsable(false)]
    public virtual uint DataLength => (uint)DataBytes.Length;
    /// <summary>
    /// Property <c>HeaderSize</c> is the chunk's header size.
    /// <para>This is usually <see cref="P3DFile.HEADER_SIZE"/> + <see cref="DataBytes"/><c>.Length</c>.</para>
    /// </summary>
    [Browsable(false)]
    public uint HeaderSize => P3DFile.HEADER_SIZE + DataLength;

    [Browsable(false)]
    public virtual string ChunkType => GetChunkType(this);

    public event Action<Chunk, int>? SizeChanged;
    protected SizeAwareList<T> CreateSizeAwareList<T>(int capacity = 0) => new(this, RecalculateSize, capacity);
    protected SizeAwareList<T> CreateSizeAwareList<T>(IList<T> values, System.Collections.Specialized.NotifyCollectionChangedEventHandler collectionChangedHandler)
    {
        var list = new SizeAwareList<T>(this, RecalculateSize, values.Count);
        list.CollectionChanged += collectionChangedHandler;
        list.AddRange(values);
        return list;
    }
    protected internal void RecalculateSize(uint oldSize)
    {
        int delta = (int)(HeaderSize - oldSize);
        if (delta == 0)
            return;

        SizeChanged?.Invoke(this, delta);
    }
    /// <summary>
    /// Property <c>Size</c> is the chunk's size.
    /// <para>This is usually <see cref="HeaderSize"/> + SUM(<see cref="Children"/>.<see cref="Size"/>).</para>
    /// </summary>
    [Browsable(false)]
    public uint Size => HeaderSize + Children.TotalSize;
    /// <summary>
    /// Property <c>Bytes</c> is the chunk's data, built from the chunk's properties and children.
    /// <para>NOTE: This will use the system's default <see cref="Endianness"/>.</para>
    /// </summary>
    [Browsable(false)]
    public byte[] Bytes
    {
        get
        {
            List<byte> bytes = [];
            bytes.AddRange(BitConverter.GetBytes(ID));
            bytes.AddRange(BitConverter.GetBytes(HeaderSize));
            bytes.AddRange(BitConverter.GetBytes(Size));
            bytes.AddRange(DataBytes);
            foreach (var chunk in Children)
                bytes.AddRange(chunk.Bytes);
            return [.. bytes];
        }
    }

    /// <summary>
    /// This constructor initialises an unknown chunk with the given <paramref name="chunkId"/>.
    /// </summary>
    /// <param name="chunkId">The chunk's identifier. See <seealso cref="ChunkIdentifier"/> for known identifiers.</param>
    protected Chunk(uint chunkId)
    {
        ID = chunkId;
        Children = new(this);
    }

    /// <summary>
    /// This constructor initialises an unknown chunk with the given <paramref name="chunkId"/>.
    /// </summary>
    /// <param name="chunkId">The chunk's identifier. See <seealso cref="ChunkIdentifier"/> for known identifiers.</param>
    protected Chunk(ChunkIdentifier chunkId) : this((uint)chunkId) { }

    /// <summary>
    /// Validates this chunk.
    /// </summary>
    /// <returns>
    /// An enumerable of <see cref="InvalidP3DException"/> representing validation errors.
    /// If the chunk is valid, returns an empty enumerable.
    /// </returns>
    public virtual IEnumerable<InvalidP3DException> ValidateChunk()
    {
        yield break;
    }

    /// <summary>
    /// Recursively validates this chunk and its children.
    /// </summary>
    /// <returns>
    /// An enumerable of <see cref="InvalidP3DException"/> representing validation errors.
    /// If the chunk and all children are valid, returns an empty enumerable.
    /// </returns>
    public IEnumerable<InvalidP3DException> ValidateChunks()
    {
        foreach (var error in ValidateChunk())
            yield return error;

        foreach (var child in Children)
            foreach (var error in child.ValidateChunks())
                yield return error;
    }

    /// <summary>
    /// Writes this chunk, including its <see cref="Children"/>, to <paramref name="bw"/>.
    /// </summary>
    /// <param name="bw">The <c>BinaryWriter</c> to write to.</param>
    public void Write(EndianAwareBinaryWriter bw)
    {
        bw.Write(ID);
        bw.Write(HeaderSize);
        bw.Write(Size);

#if DEBUG
        var startPos = bw.BaseStream.Position;
#endif
        WriteData(bw);
#if DEBUG
        var length = bw.BaseStream.Position - startPos;
        if (length != HeaderSize - 12)
        {
            ChunkIdentifier chunkIdentifier = (ChunkIdentifier)ID;
            Debugger.Break();
        }
#endif

        foreach (var chunk in Children)
            chunk.Write(bw);
    }

    public Chunk Clone()
    {
        var chunk = CloneSelf();
        foreach (var child in Children)
            chunk.Children.Add(child.Clone());
        return chunk;
    }

    private readonly Dictionary<Type, List<Chunk>> _chunksByType = [];
    private readonly Dictionary<(Type, string name), List<NamedChunk>> _namedChunks = new(ChunkKeyComparer.Instance);
    private readonly Dictionary<(Type, string name), List<ParamChunk>> _paramChunks = new(ChunkKeyComparer.Instance);
	private readonly Dictionary<NamedChunk, (Type Type, string Name)> _namedChunkKeys = [];
	private readonly Dictionary<ParamChunk, (Type Type, string Param)> _paramChunkKeys = [];

	private void AddNamedChunk(NamedChunk chunk)
	{
		var key = (chunk.GetType(), chunk.Name);

		ListHelper.InsertSorted(_namedChunks, key, chunk);
		_namedChunkKeys[chunk] = key;
	}

	private void RemoveNamedChunk(NamedChunk chunk)
	{
		if (!_namedChunkKeys.TryGetValue(chunk, out var key))
			return;

		_namedChunkKeys.Remove(chunk);

		if (!_namedChunks.TryGetValue(key, out var chunks))
			return;

		chunks.Remove(chunk);

		for (var i = chunks.Count - 1; i >= 0; i--)
		{
			if (chunks[i].IndexInParent == -1)
				_namedChunkKeys.Remove(chunks[i]);
		}

		ListHelper.CleanListInDictionary(_namedChunks, key);
	}

	private void AddParamChunk(ParamChunk chunk)
	{
		var key = (chunk.GetType(), chunk.Param);

		ListHelper.InsertSorted(_paramChunks, key, chunk);
		_paramChunkKeys[chunk] = key;
	}

	private void RemoveParamChunk(ParamChunk chunk)
	{
		if (!_paramChunkKeys.TryGetValue(chunk, out var key))
			return;

		_paramChunkKeys.Remove(chunk);

		if (!_paramChunks.TryGetValue(key, out var chunks))
			return;

		chunks.Remove(chunk);

		for (var i = chunks.Count - 1; i >= 0; i--)
			if (chunks[i].IndexInParent == -1)
				_paramChunkKeys.Remove(chunks[i]);

		ListHelper.CleanListInDictionary(_paramChunks, key);
	}

	internal void ReindexNamedChild(NamedChunk child)
	{
		RemoveNamedChunk(child);
		AddNamedChunk(child);
	}

	internal void ReindexParamChild(ParamChunk child)
	{
		RemoveParamChunk(child);
		AddParamChunk(child);
	}

	public Chunk? GetFirstChunkOfType(Type chunkType)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!_chunksByType.TryGetValue(chunkType, out var chunks))
            return null;

        if (!typeof(Chunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(Chunk)}", nameof(chunkType));

        return chunks[0];
    }

    public T? GetFirstChunkOfType<T>() where T : Chunk => _chunksByType.TryGetValue(typeof(T), out var chunks) ? (T)chunks[0] : null;

    public NamedChunk? GetFirstChunkOfType(Type chunkType, string name)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!_namedChunks.TryGetValue((chunkType, name), out var namedChunks))
            return null;

        if (!typeof(NamedChunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(NamedChunk)}", nameof(chunkType));

        return namedChunks[0];
    }

    public T? GetFirstChunkOfType<T>(string name) where T : NamedChunk => _namedChunks.TryGetValue((typeof(T), name), out var namedChunks) ? (T)namedChunks[0] : null;

    public ParamChunk? GetFirstParamOfType(Type chunkType, string param)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!_paramChunks.TryGetValue((chunkType, param), out var paramChunks))
            return null;

        if (!typeof(ParamChunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(ParamChunk)}", nameof(chunkType));

        return paramChunks[0];
    }

    public T? GetFirstParamOfType<T>(string param) where T : ParamChunk => _paramChunks.TryGetValue((typeof(T), param), out var paramChunks) ? (T)paramChunks[0] : null;

    public Chunk? GetLastChunkOfType(Type chunkType)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!_chunksByType.TryGetValue(chunkType, out var chunks))
            return null;

        if (!typeof(Chunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(Chunk)}", nameof(chunkType));

        return chunks[chunks.Count - 1];
    }

    public T? GetLastChunkOfType<T>() where T : Chunk => _chunksByType.TryGetValue(typeof(T), out var chunks) ? (T)chunks[chunks.Count - 1] : null;

    public NamedChunk? GetLastChunkOfType(Type chunkType, string name)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!_namedChunks.TryGetValue((chunkType, name), out var namedChunks))
            return null;

        if (!typeof(NamedChunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(NamedChunk)}", nameof(chunkType));

        return namedChunks[namedChunks.Count - 1];
    }

    public T? GetLastChunkOfType<T>(string name) where T : NamedChunk => _namedChunks.TryGetValue((typeof(T), name), out var namedChunks) ? (T)namedChunks[namedChunks.Count - 1] : null;

    public ParamChunk? GetLastParamOfType(Type chunkType, string param)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!_paramChunks.TryGetValue((chunkType, param), out var paramChunks))
            return null;

        if (!typeof(ParamChunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(ParamChunk)}", nameof(chunkType));

        return paramChunks[paramChunks.Count - 1];
    }

    public T? GetLastParamOfType<T>(string param) where T : ParamChunk => _paramChunks.TryGetValue((typeof(T), param), out var paramChunks) ? (T)paramChunks[paramChunks.Count - 1] : null;

    public IReadOnlyList<T> GetChunksOfType<T>() where T : Chunk
    {
        if (!_chunksByType.TryGetValue(typeof(T), out var chunks))
            return [];

        return new CastedReadOnlyList<Chunk, T>(chunks);
    }

	public IReadOnlyList<Chunk> GetChunksOfType(Type chunkType)
	{
		if (chunkType == null)
			throw new ArgumentNullException(nameof(chunkType));

		if (!typeof(Chunk).IsAssignableFrom(chunkType))
			throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(Chunk)}.", nameof(chunkType));

		if (!_chunksByType.TryGetValue(chunkType, out var chunks))
			return [];

		return chunks;
	}

	public IReadOnlyList<T> GetChunksOfType<T>(string name) where T : NamedChunk
    {
        if (!_namedChunks.TryGetValue((typeof(T), name), out var namedChunks))
            return [];

        return new CastedReadOnlyList<NamedChunk, T>(namedChunks);
    }

    public IReadOnlyList<T> GetParamsOfType<T>(string param) where T : ParamChunk
    {
        if (!_paramChunks.TryGetValue((typeof(T), param), out var paramChunks))
            return [];

        return new CastedReadOnlyList<ParamChunk, T>(paramChunks);
	}

	public IReadOnlyList<T> GetChunksOfTypeInParentHierarchy<T>() where T : Chunk
	{
        var chunks = new List<T>();

		var currentParentFile = ParentFile;
        var currentParentChunk = ParentChunk;
		var currentIndex = IndexInParent;

        while (currentParentChunk != null)
        {
			foreach (var chunk in currentParentChunk.GetChunksOfType<T>())
			{
				if (chunk.IndexInParent > currentIndex)
					break;

				chunks.Add(chunk);
			}

			currentIndex = currentParentChunk.IndexInParent;
			currentParentFile = currentParentChunk.ParentFile;

			if (currentParentFile != null)
				break;

			currentParentChunk = currentParentChunk.ParentChunk;
		}

        if (currentParentFile != null)
        {
            foreach (var chunk in currentParentFile.GetChunksOfType<T>())
            {
                if (chunk.IndexInParent > currentIndex)
                    break;

                chunks.Add(chunk);
            }
		}

		return chunks;
	}

	public IReadOnlyList<Chunk> GetChunksOfTypeInParentHierarchy(Type chunkType)
	{
		if (chunkType == null)
			throw new ArgumentNullException(nameof(chunkType));

		if (!typeof(Chunk).IsAssignableFrom(chunkType))
			throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(Chunk)}.", nameof(chunkType));

		var chunks = new List<Chunk>();

		var currentParentFile = ParentFile;
		var currentParentChunk = ParentChunk;
		var currentIndex = IndexInParent;

		while (currentParentChunk != null)
		{
			foreach (var chunk in currentParentChunk.GetChunksOfType(chunkType))
			{
				if (chunk.IndexInParent > currentIndex)
					break;

				chunks.Add(chunk);
			}

			currentIndex = currentParentChunk.IndexInParent;
			currentParentFile = currentParentChunk.ParentFile;

			if (currentParentFile != null)
				break;

			currentParentChunk = currentParentChunk.ParentChunk;
		}

		if (currentParentFile != null)
		{
			foreach (var chunk in currentParentFile.GetChunksOfType(chunkType))
			{
				if (chunk.IndexInParent > currentIndex)
					break;

				chunks.Add(chunk);
			}
		}

		return chunks;
	}

	public IReadOnlyList<Chunk> GetChunksInParentHierarchy()
	{
		var chunks = new List<Chunk>();

		var currentParentFile = ParentFile;
		var currentParentChunk = ParentChunk;
		var currentIndex = IndexInParent;

		while (currentParentChunk != null)
		{
            for (var i = 0; i < currentIndex; i++)
                chunks.Add(currentParentChunk.Children[i]);

			currentIndex = currentParentChunk.IndexInParent;
			currentParentFile = currentParentChunk.ParentFile;

			if (currentParentFile != null)
				break;

			currentParentChunk = currentParentChunk.ParentChunk;
		}

		if (currentParentFile != null)
		{
			for (var i = 0; i < currentIndex; i++)
				chunks.Add(currentParentFile.Chunks[i]);
		}

		return chunks;
	}

	public NamedChunk? FindNamedChunkInParentHierarchy(Type chunkType, string name)
    {
        if (chunkType == null)
            throw new ArgumentNullException(nameof(chunkType));

        if (!typeof(NamedChunk).IsAssignableFrom(chunkType))
            throw new ArgumentException($"{chunkType.Name} must inherit from {nameof(NamedChunk)}", nameof(chunkType));

        var currentParentFile = ParentFile;
        var currentIndex = IndexInParent;
        if (currentParentFile != null)
        {
            var chunk = currentParentFile.GetFirstChunkOfType(chunkType, name);
            if (chunk != null && chunk.IndexInParent < currentIndex)
                return chunk;

            var sets = currentParentFile.GetChunksOfType<SetChunk>(name);
            foreach (var set in sets)
            {
                if (set.IndexInParent > currentIndex)
                    break;

                if (set.GetSetType() == chunkType)
                    return (NamedChunk)set.Children[0];
            }

            return null;
        }

        var current = ParentChunk;
        while (current != null)
        {
            var chunk = current.GetFirstChunkOfType(chunkType, name);
            if (chunk != null && chunk.IndexInParent < currentIndex)
                return chunk;

            currentParentFile = current.ParentFile;
            currentIndex = current.IndexInParent;

            if (currentParentFile != null)
            {
                chunk = currentParentFile.GetFirstChunkOfType(chunkType, name);
                if (chunk != null && chunk.IndexInParent < currentIndex)
                    return chunk;

                var sets = currentParentFile.GetChunksOfType<SetChunk>(name);
                foreach (var set in sets)
                {
                    if (set.IndexInParent > currentIndex)
                        break;

                    if (set.GetSetType() == chunkType)
                        return (NamedChunk)set.Children[0];
                }

                return null;
            }

            current = current.ParentChunk;
        }

        return null;
    }

    public T? FindNamedChunkInParentHierarchy<T>(string name) where T : NamedChunk
    {
        var chunkType = typeof(T);

        var currentParentFile = ParentFile;
        var currentIndex = IndexInParent;
        if (currentParentFile != null)
        {
            var chunk = currentParentFile.GetFirstChunkOfType<T>(name);
            if (chunk != null && chunk.IndexInParent < currentIndex)
                return chunk;

            var sets = currentParentFile.GetChunksOfType<SetChunk>(name);
            foreach (var set in sets)
            {
                if (set.IndexInParent > currentIndex)
                    break;

                if (set.GetSetType() == chunkType)
                    return (T)set.Children[0];
            }

            return null;
        }

        var current = ParentChunk;
        while (current != null)
        {
            var chunk = current.GetFirstChunkOfType<T>(name);
            if (chunk != null && chunk.IndexInParent < currentIndex)
                return chunk;

            currentParentFile = current.ParentFile;
            currentIndex = current.IndexInParent;

            if (currentParentFile != null)
            {
                chunk = currentParentFile.GetFirstChunkOfType<T>(name);
                if (chunk != null && chunk.IndexInParent < currentIndex)
                    return chunk;

                var sets = currentParentFile.GetChunksOfType<SetChunk>(name);
                foreach (var set in sets)
                {
                    if (set.IndexInParent > currentIndex)
                        break;

                    if (set.GetSetType() == chunkType)
                        return (T)set.Children[0];
                }

                return null;
            }

            current = current.ParentChunk;
        }

        return null;
    }

    private readonly Dictionary<uint, uint> _childCounts = [];
    public uint GetChildCount() => (uint)Children.Count;

    public uint GetChildCount(ChunkIdentifier chunkIdentifier) => GetChildCount((uint)chunkIdentifier);

    public uint GetChildCount(uint chunkID) => _childCounts.TryGetValue(chunkID, out var count) ? count : 0;

    public P3DFile? GetP3DFile()
    {
        var chunk = this;
        while (chunk.ParentChunk != null)
            chunk = chunk.ParentChunk;
        return chunk.ParentFile;
    }

    public List<int>? GetChunkHierarchy()
    {
        if (ParentFile == null && ParentChunk == null)
            return null;

        var indices = new List<int>();
        var current = this;
        while (current != null && current.ParentChunk != null)
        {
            indices.Add(current.IndexInParent);
            current = current.ParentChunk;
        }

        if (current?.ParentFile == null)
            return null;
        indices.Add(current.IndexInParent);

        return indices;
    }

	public bool IsBefore(Chunk other)
	{
		var thisHierarchy = GetChunkHierarchy();
		var otherHierarchy = other.GetChunkHierarchy();

		if (thisHierarchy == null || otherHierarchy == null)
			return false;

		for (var i = thisHierarchy.Count - 1; i >= 0 && i < otherHierarchy.Count; i--)
		{
			if (thisHierarchy[i] != otherHierarchy[i])
				return thisHierarchy[i] < otherHierarchy[i];
		}

		return thisHierarchy.Count > otherHierarchy.Count;
	}

	/// <summary>
	/// Writes the chunk's properties to <paramref name="bw"/>.
	/// <para>This should be overwritten for known chunks.</para>
	/// </summary>
	/// <param name="bw">The <c>BinaryWriter</c> to write to.</param>
	protected abstract void WriteData(EndianAwareBinaryWriter bw);

    private void ProcessAddedChild(Chunk child)
    {
        _childCounts.TryGetValue(child.ID, out var count);
        _childCounts[child.ID] = count + 1;

        var childType = child.GetType();
        ListHelper.InsertSorted(_chunksByType, childType, child);

        if (child is NamedChunk namedChunk)
            AddNamedChunk(namedChunk);
        else if (child is ParamChunk paramChunk)
            AddParamChunk(paramChunk);
    }

    private void ProcessRemovedChild(Chunk child)
    {
        if (_childCounts.TryGetValue(child.ID, out var count))
        {
            if (count == 1)
                _childCounts.Remove(child.ID);
            else
                _childCounts[child.ID] = count - 1;
        }

        var childType = child.GetType();
        ListHelper.CleanListInDictionary(_chunksByType, childType);

        if (child is NamedChunk namedChunk)
            RemoveNamedChunk(namedChunk);
        else if (child is ParamChunk paramChunk)
            RemoveParamChunk(paramChunk);
    }

    public event Action<string>? PropertyChanged;
    protected internal void OnPropertyChanged(string propertyName)
    {
        if (propertyName == nameof(NamedChunk.Name) && this is NamedChunk namedChunk)
        {
            if (ParentChunk is { } parent)
                parent.ReindexNamedChild(namedChunk);
            else
                ParentFile?.ReindexNamedChunk(namedChunk);
        }
        else if (propertyName == nameof(ParamChunk.Param) && this is ParamChunk paramChunk)
		{
			if (ParentChunk is { } parent)
				parent.ReindexParamChild(paramChunk);
			else
				ParentFile?.ReindexParamChunk(paramChunk);
		}

        PropertyChanged?.Invoke(propertyName);
    }

    public event Action<Chunk>? ChildAdded;
    protected internal void OnChildAdded(Chunk child)
    {
        ProcessAddedChild(child);

        ChildAdded?.Invoke(child);
        PropertyChanged?.Invoke(nameof(Children));
    }

    public event Action<Chunk, int>? ChildRemoved;
    protected internal void OnChildRemoved(Chunk child, int oldIndex)
    {
        ProcessRemovedChild(child);

        ChildRemoved?.Invoke(child, oldIndex);
        PropertyChanged?.Invoke(nameof(Children));
    }

    public event Action<IReadOnlyList<Chunk>>? ChildrenAdded;
    protected internal void OnChildrenAdded(IReadOnlyList<Chunk> children)
    {
        foreach (var child in children)
            ProcessAddedChild(child);

        ChildrenAdded?.Invoke(children);
        PropertyChanged?.Invoke(nameof(Children));
    }

    public event Action<IReadOnlyList<(Chunk child, int oldIndex)>>? ChildrenRemoved;
    protected internal void OnChildrenRemoved(IReadOnlyList<(Chunk child, int oldIndex)> children)
    {
        foreach (var (child, _) in children)
            ProcessRemovedChild(child);

        ChildrenRemoved?.Invoke(children);
        PropertyChanged?.Invoke(nameof(Children));
    }

    public event Action<IReadOnlyList<(Chunk chunk, int oldIndex)>>? ChildrenCleared;
    protected internal void OnChildrenCleared(IReadOnlyList<(Chunk chunk, int oldIndex)> children)
    {
        _childCounts.Clear();
        _chunksByType.Clear();
        _namedChunks.Clear();
        _paramChunks.Clear();
        ChildrenCleared?.Invoke(children);
        PropertyChanged?.Invoke(nameof(Children));
    }

    /// <summary>
    /// Creates a clone of the current chunk.
    /// </summary>
    /// <returns>A duplicate of the current chunk.</returns>
    protected abstract Chunk CloneSelf();

    public override string ToString()
    {
        var sb = new StringBuilder(ChunkType);

        if (IncludeChunkIDInString)
            sb.Append($" (0x{ID:X})");

        return sb.ToString();
    }

	/// <summary>
	/// Checks whether <paramref name="obj"/> has the same data as this chunk.
	/// </summary>
	public bool DataEquals(Chunk? chunk)
    {
		if (ReferenceEquals(this, chunk))
			return true;

		if (chunk is null)
			return false;

		if (ID != chunk.ID)
			return false;

        if (Size != chunk.Size)
            return false;

		var dataLength = DataLength;
		if (dataLength != chunk.DataLength)
			return false;

		var childCount = Children.Count;
		if (childCount != chunk.Children.Count)
			return false;

		var dataBytes = DataBytes;
		var dataBytes2 = chunk.DataBytes;

		for (var i = 0; i < dataLength; i++)
			if (dataBytes[i] != dataBytes2[i])
				return false;

		for (var i = 0; i < childCount; i++)
			if (!Children[i].DataEquals(chunk.Children[i]))
				return false;

		return true;
	}

	/// <summary>
	/// Checks whether <paramref name="obj"/> is the same instance as this chunk.
	/// </summary>
	public override bool Equals(object? obj) => ReferenceEquals(this, obj);

	/// <summary>
	/// Generates a hash code based on this chunk's object identity.
	/// </summary>
	public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);

	/// <summary>
	/// Checks whether both references point to the same instance.
	/// </summary>
	public static bool operator ==(Chunk? left, Chunk? right) => ReferenceEquals(left, right);

	/// <summary>
	/// Checks whether both references point to different instances.
	/// </summary>
	public static bool operator !=(Chunk? left, Chunk? right) => !ReferenceEquals(left, right);

	protected static string GetChunkType(Chunk chunk)
    {
        if (Enum.IsDefined(typeof(ChunkIdentifier), (ChunkIdentifier)chunk.ID))
            return ((ChunkIdentifier)chunk.ID).ToString().Replace("_", " ");

        var chunkType = chunk.GetType().Name;
        if (chunkType.EndsWith("Chunk"))
            chunkType = chunkType.Substring(0, chunkType.Length - 5);
        return chunkType;
    }
}

public class UnknownChunk : Chunk
{
    private readonly Action _dataChanged;
    private ObservableByteArray _data;
    /// <summary>
    /// Property <c>Data</c> is the chunk's header data.
    /// </summary>
    public ObservableByteArray Data
    {
        get => _data;
        set
        {
            if (ReferenceEquals(_data, value))
                return;

            var oldSize = HeaderSize;
            if (value is ObservableByteArray oba)
                _data = new(oba.RawArray, _dataChanged);
            else
                _data = new(value?.ToArray() ?? [], _dataChanged);
            RecalculateSize(oldSize);
            _dataChanged();
        }
    }

    public override byte[] DataBytes => Data.RawArray;

    public override uint DataLength => (uint)Data.Length;

    /// <summary>
    /// This constructor initialises an unknown chunk with the given <paramref name="chunkId"/>. It sets <see cref="Data"/> to <paramref name="data"/>.
    /// </summary>
    /// <param name="chunkId">The chunk's identifier. See <seealso cref="ChunkIdentifier"/> for known identifiers.</param>
    /// <param name="data">The chunks's data. Be aware that this must be formatted in the system's default <see cref="Endianness"/>.</param>
    public UnknownChunk(uint chunkId, byte[] data) : base(chunkId)
    {
        ID = chunkId;

        _dataChanged = () => OnPropertyChanged(nameof(Data));
        _data = new((byte[])data.Clone(), _dataChanged);
    }

    protected override void WriteData(EndianAwareBinaryWriter bw) => bw.Write(DataBytes);

    protected override Chunk CloneSelf() => new UnknownChunk(ID, DataBytes);

    public override string ToString() => $"{ChunkType} 0x{ID:X}";
}