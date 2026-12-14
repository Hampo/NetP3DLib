using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;
using NetP3DLib.P3D.Extensions;
using NetP3DLib.P3D.Types;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class ShaderDefinitionChunk : NamedChunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Shader_Definition;

    private readonly P3DLongString _definition;
    public string Definition
    {
        get => _definition?.Value ?? string.Empty;
        set => _definition.Value = value;
    }

    public override byte[] DataBytes
    {
        get
        {
            var data = new ChunkDataWriter((int)DataLength);

            data.WriteP3DString(Name);
            data.WriteP3DLongString(Definition);

            return data.ToArray();
        }
    }
    public override uint DataLength => BinaryExtensions.GetP3DStringLength(Name) + BinaryExtensions.GetP3DLongStringLength(Definition);

    public ShaderDefinitionChunk(EndianAwareBinaryReader br) : this(br.ReadP3DString(), br.ReadP3DLongString())
    {
    }

    public ShaderDefinitionChunk(string name, string definition) : base(ChunkID, name)
    {
        _definition = new(this, definition, nameof(Definition));
    }

    protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.WriteP3DString(Name);
        bw.WriteP3DLongString(Definition);
    }

    protected override Chunk CloneSelf() => new ShaderDefinitionChunk(Name, Definition);
}