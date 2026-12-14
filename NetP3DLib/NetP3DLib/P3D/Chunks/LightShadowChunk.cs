using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class LightShadowChunk : Chunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Light_Shadow;

    private uint _shadow;
    public bool Shadow
    {
        get => _shadow == 1;
        set
        {
            if (Shadow == value)
                return;

            _shadow = value ? 1u : 0u;
            OnPropertyChanged(nameof(Shadow));
        }
    }

    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.Write(_shadow);

            return data.ToArray();
        }
    }
    public override uint DataLength => sizeof(uint);

    public LightShadowChunk(EndianAwareBinaryReader br) : this(br.ReadUInt32())
    {
    }

    public LightShadowChunk(bool shadow) : this(shadow ? 1u : 0u)
    {
    }

    public LightShadowChunk(uint shadow) : base(ChunkID)
    {
        _shadow = shadow;
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.Write(_shadow);
    }

    protected override Chunk CloneSelf() => new LightShadowChunk(Shadow);
}