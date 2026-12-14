using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;
using NetP3DLib.P3D.Extensions;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class OldScenegraphBranchChunk : NamedChunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Old_Scenegraph_Branch;

    public uint NumChildren => (uint)Children.Count;

    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.WriteP3DString(Name);
            data.Write(NumChildren);

            return data.ToArray();
        }
    }
    public override uint DataLength => BinaryExtensions.GetP3DStringLength(Name) + sizeof(uint);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0059:Unnecessary assignment of a value", Justification = "We want to read the value to progress the BinaryReader, but not set the value anywhere because it's calculated dynamically.")]
    public OldScenegraphBranchChunk(EndianAwareBinaryReader br) : this(br.ReadP3DString())
    {
        var numChildren = br.ReadUInt32();
    }

    public OldScenegraphBranchChunk(string name) : base(ChunkID, name)
    {
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.WriteP3DString(Name);
        bw.Write(NumChildren);
    }

    protected override Chunk CloneSelf() => new OldScenegraphBranchChunk(Name);
}