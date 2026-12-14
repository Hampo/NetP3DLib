using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class FrameControllerListChunk : Chunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Frame_Controller_List;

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
    
    public uint NumControllers => GetChildCount(ChunkIdentifier.Frame_Controller);

    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.Write(Version);
            data.Write(NumControllers);

            return data.ToArray();
        }
    }
    public override uint DataLength => sizeof(uint) + sizeof(uint);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0059:Unnecessary assignment of a value", Justification = "We want to read the value to progress the BinaryReader, but not set the value anywhere because it's calculated dynamically.")]
    public FrameControllerListChunk(EndianAwareBinaryReader br) : this(br.ReadUInt32())
    {
        var numControllers = br.ReadUInt32();
    }

    public FrameControllerListChunk(uint version) : base(ChunkID)
    {
        _version = version;
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.Write(Version);
        bw.Write(NumControllers);
    }

    protected override Chunk CloneSelf() => new FrameControllerListChunk(Version);
}
