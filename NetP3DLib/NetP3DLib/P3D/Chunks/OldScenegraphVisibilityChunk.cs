using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;
using NetP3DLib.P3D.Extensions;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class OldScenegraphVisibilityChunk : NamedChunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Old_Scenegraph_Visibility;

    public uint NumChildren => (uint)Children.Count;
    private uint _isVisible;
    public bool IsVisible
    {
        get => _isVisible != 0;
        set
        {
            if (IsVisible == value)
                return;

            _isVisible = value ? 1u : 0u;
            OnPropertyChanged(nameof(IsVisible));
        }
    }

    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.WriteP3DString(Name);
            data.Write(NumChildren);
            data.Write(_isVisible);

            return data.ToArray();
        }
    }
    public override uint DataLength => BinaryExtensions.GetP3DStringLength(Name) + sizeof(uint) + sizeof(uint);

    public OldScenegraphVisibilityChunk(EndianAwareBinaryReader br) : this(br.ReadP3DString(), br.SkipAndRead(sizeof(uint), br.ReadUInt32))
    {
    }

    public OldScenegraphVisibilityChunk(string name, bool isVisible) : this(name, isVisible ? 1u : 0u)
    {
    }

    public OldScenegraphVisibilityChunk(string name, uint isVisible) : base(ChunkID, name)
    {
        _isVisible = isVisible;
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.WriteP3DString(Name);
        bw.Write(NumChildren);
        bw.Write(_isVisible);
    }

    protected override Chunk CloneSelf() => new OldScenegraphVisibilityChunk(Name, IsVisible);
}