using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class LightDecayRangeRotationYChunk : Chunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Light_Decay_Range_Rotation_Y;

    private float _rotationY;
    public float RotationY
    {
        get => _rotationY;
        set
        {
            if (_rotationY == value)
                return;
    
            _rotationY = value;
            OnPropertyChanged(nameof(RotationY));
        }
    }
    
    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.Write(RotationY);

            return data.ToArray();
        }
    }
    public override uint DataLength => sizeof(uint);

    public LightDecayRangeRotationYChunk(EndianAwareBinaryReader br) : this(br.ReadSingle())
    {
    }

    public LightDecayRangeRotationYChunk(float rotationY) : base(ChunkID)
    {
        _rotationY = rotationY;
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.Write(RotationY);
    }

    protected override Chunk CloneSelf() => new LightDecayRangeRotationYChunk(RotationY);
}
