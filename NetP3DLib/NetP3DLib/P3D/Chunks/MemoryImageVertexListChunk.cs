using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Collections;
using NetP3DLib.P3D.Enums;
using NetP3DLib.P3D.Exceptions;
using NetP3DLib.P3D.Extensions;
using System;
using System.Collections.Generic;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class MemoryImageVertexListChunk : Chunk
{
	public const ChunkIdentifier ChunkID = ChunkIdentifier.Memory_Image_Vertex_List;

	private uint _version;
	public uint Version
	{
		get => _version;
		set
		{
			if (_version == value)
				return;

			_version = value;
			OnPropertyChanged(nameof(Version));
		}
	}

	private uint _param;
	public uint Param
	{
		get => _param;
		set
		{
			if (_param == value)
				return;

			_param = value;
			OnPropertyChanged(nameof(Param));
		}
	}

	public uint VertexSize
	{
		get => (uint)(Vertex?.Count ?? 0);
		set
		{
			if (value == VertexSize)
				return;

			if (value < VertexSize)
			{
				Vertex.RemoveRange((int)value, (int)(VertexSize - value));
			}
			else
			{
				int count = (int)(value - VertexSize);
				var newVertices = new byte[count];

				for (var i = 0; i < count; i++)
					newVertices[i] = default;

				Vertex.AddRange(newVertices);
			}
		}
	}
	public SizeAwareList<byte> Vertex { get; }

	private uint Stride
	{
		get
		{
			if (ParentChunk is not OldPrimitiveGroupChunk oldPrimitiveGroupChunk)
				return 0;

			var vertexType = oldPrimitiveGroupChunk.VertexType;

			var sizePerVertex = 12u;

			if (vertexType.HasFlag(OldPrimitiveGroupChunk.VertexTypes.Normals))
				sizePerVertex += 4;

			var colourCount = 0u;
			if (vertexType.HasFlag(OldPrimitiveGroupChunk.VertexTypes.Colours))
				colourCount = 1;
			else if (vertexType.HasFlag(OldPrimitiveGroupChunk.VertexTypes.Colours2))
				colourCount = ((uint)vertexType >> 15) & 7;
			sizePerVertex += colourCount * 4;

			if (vertexType.HasFlag(OldPrimitiveGroupChunk.VertexTypes.Specular))
				sizePerVertex += 4;

			var uvCount = (uint)vertexType & 0xF;
			sizePerVertex += uvCount * 8;

			if (vertexType.HasFlag(OldPrimitiveGroupChunk.VertexTypes.Binormal))
				sizePerVertex += 12;

			if (vertexType.HasFlag(OldPrimitiveGroupChunk.VertexTypes.Tangent))
				sizePerVertex += 12;

			return sizePerVertex;
		}
	}
	public uint NumVertices
	{
		get
		{
			var stride = Stride;

			return stride == 0 ? 0 : VertexSize / stride;
		}
	}

	public override byte[] DataBytes
	{
		get
		{
			var data = new List<byte>((int)DataLength);

			data.AddRange(BitConverter.GetBytes(Version));
			data.AddRange(BitConverter.GetBytes(Param));
			data.AddRange(BitConverter.GetBytes(VertexSize));
			data.AddRange(Vertex);

			return [.. data];
		}
	}
	public override uint DataLength => sizeof(uint) + sizeof(uint) + sizeof(uint) + VertexSize;

	public MemoryImageVertexListChunk(EndianAwareBinaryReader br) : this(br.ReadUInt32(), br.ReadUInt32(), br.ReadByteArray(out _))
	{
	}

	public MemoryImageVertexListChunk(uint version, uint param, IList<byte> vertex) : base(ChunkID)
	{
		_version = version;
		_param = param;
		Vertex = CreateSizeAwareList(vertex, Vertex_CollectionChanged);
	}

	private void Vertex_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => OnPropertyChanged(nameof(Vertex));

	public override IEnumerable<InvalidP3DException> ValidateChunk()
	{
		foreach (var error in base.ValidateChunk())
			yield return error;

		var stride = Stride;
		if (stride != 0 && VertexSize % stride != 0)
			yield return new InvalidP3DException(this, $"The parent {nameof(OldPrimitiveGroupChunk)} has an invalid {nameof(OldPrimitiveGroupChunk.VertexType)}, as the {nameof(VertexSize)} does not fit.");
	}

	protected override void WriteData(EndianAwareBinaryWriter bw)
	{
		bw.Write(Version);
		bw.Write(Param);
		bw.Write(VertexSize);
		bw.Write([.. Vertex]);
	}

	protected override Chunk CloneSelf() => new MemoryImageVertexListChunk(Version, Param, Vertex);
}
