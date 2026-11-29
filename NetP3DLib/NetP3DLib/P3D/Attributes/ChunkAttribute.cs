using NetP3DLib.P3D.Enums;
using System;

namespace NetP3DLib.P3D.Attributes;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class ChunkAttribute : Attribute
{
    public uint Identifier { get; }

    public ChunkAttribute(uint identifier)
    {
        Identifier = identifier;
    }

    public ChunkAttribute(ChunkIdentifier identifier) : this((uint)identifier) { }
}
