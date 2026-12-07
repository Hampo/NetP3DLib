using NetP3DLib.IO;
using NetP3DLib.P3D.Attributes;
using NetP3DLib.P3D.Enums;
using NetP3DLib.P3D.Extensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace NetP3DLib.P3D.Chunks;

[Chunk(ChunkID)]
public class FrontendTextBibleChunk : NamedChunk
{
    public const ChunkIdentifier ChunkID = ChunkIdentifier.Frontend_Text_Bible;

    public uint NumLanguages => (uint)Languages.Length;
    public string Languages
    {
        get
        {
            var sb = new StringBuilder();
            foreach (var frontendLanguageChunk in GetChunksOfType<FrontendLanguageChunk>())
                sb.Append(frontendLanguageChunk.Language);
            return sb.ToString();
        }
    }

    public override byte[] DataBytes
    {
        get
        {
            var data = new List<byte>((int)DataLength);

            data.AddRange(BinaryExtensions.GetP3DStringBytes(Name));
            data.AddRange(BitConverter.GetBytes(NumLanguages));
            data.AddRange(BinaryExtensions.GetP3DStringBytes(Languages));

            return [.. data];
        }
    }
    public override uint DataLength => BinaryExtensions.GetP3DStringLength(Name) + sizeof(uint) + BinaryExtensions.GetP3DStringLength(Languages);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0059:Unnecessary assignment of a value", Justification = "We want to read the value to progress the BinaryReader, but not set the value anywhere because it's calculated dynamically.")]
    public FrontendTextBibleChunk(EndianAwareBinaryReader br) : this(br.ReadP3DString())
    {
        var numLanguages = br.ReadUInt32();
        var languages = br.ReadP3DString();
    }

    public FrontendTextBibleChunk(string name) : base(ChunkID, name)
    {
		ChildAdded += FrontendTextBibleChunk_ChildAdded;
		ChildrenAdded += FrontendTextBibleChunk_ChildrenAdded;

		ChildRemoved += FrontendTextBibleChunk_ChildRemoved;
		ChildrenRemoved += FrontendTextBibleChunk_ChildrenRemoved;
		ChildrenCleared += FrontendTextBibleChunk_ChildrenRemoved;
	}

	private void FrontendTextBibleChunk_ChildAdded(Chunk child)
	{
        if (child is not FrontendLanguageChunk)
            return;

        LanguagesChanged(1);
	}

	private void FrontendTextBibleChunk_ChildrenAdded(IReadOnlyList<Chunk> children)
	{
        var newLanguages = 0;
        foreach (var chunk in children)
            if (chunk is FrontendLanguageChunk)
                newLanguages++;

        LanguagesChanged(newLanguages);
	}

	private void FrontendTextBibleChunk_ChildRemoved(Chunk child, int oldIndex)
	{
		if (child is not FrontendLanguageChunk)
			return;

        LanguagesChanged(-1);
	}

	private void FrontendTextBibleChunk_ChildrenRemoved(IReadOnlyList<(Chunk chunk, int oldIndex)> children)
	{
		var removedLanguages = 0;
		foreach (var (chunk, oldIndex) in children)
			if (chunk is FrontendLanguageChunk)
				removedLanguages++;

        LanguagesChanged(-removedLanguages);
	}

    private void LanguagesChanged(int newLanguages)
    {
        if (newLanguages == 0)
            return;

        var oldSize = BinaryExtensions.GetP3DStringLength(newLanguages > 0 ? Languages.Substring(newLanguages) : (Languages + new string('A', -newLanguages)));
		var newSize = BinaryExtensions.GetP3DStringLength(Languages);
		var diff = (long)newSize - oldSize;

		RecalculateSize(checked((uint)(HeaderSize - diff)));

		OnPropertyChanged(nameof(Languages));
	}

	protected override void WriteData(EndianAwareBinaryWriter bw)
    {
        bw.WriteP3DString(Name);
        bw.Write(NumLanguages);
        bw.WriteP3DString(Languages);
    }

    protected override Chunk CloneSelf() => new FrontendTextBibleChunk(Name);
}