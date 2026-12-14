using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;
using System.ComponentModel;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class OldBillboardPerspectiveInfoChunk : Chunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Old_Billboard_Perspective_Info;

    private uint _version;
    [DefaultValue(0)]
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
    
    private uint _perspectiveScale;
    public bool PerspectiveScale
    {
        get => _perspectiveScale != 0;
        set
        {
            if (PerspectiveScale == value)
                return;

            _perspectiveScale = value ? 1u : 0u;
            OnPropertyChanged(nameof(PerspectiveScale));
        }
    }

    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.Write(Version);
            data.Write(_perspectiveScale);

            return data.ToArray();
        }
    }
    public override uint DataLength => sizeof(uint) + sizeof(uint);

    public OldBillboardPerspectiveInfoChunk(EndianAwareBinaryReader br) : this(br.ReadUInt32(), br.ReadUInt32())
    {
    }

    public OldBillboardPerspectiveInfoChunk(uint version, bool perspectiveScale) : this(version, perspectiveScale ? 1u : 0u)
    {
    }

    public OldBillboardPerspectiveInfoChunk(uint version, uint perspectiveScale) : base(ChunkID)
    {
        _version = version;
        _perspectiveScale = perspectiveScale;
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.Write(Version);
        bw.Write(_perspectiveScale);
    }

    protected override Chunk CloneSelf() => new OldBillboardPerspectiveInfoChunk(Version, PerspectiveScale);
}
