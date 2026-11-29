using System.IO;

namespace NetP3DLib.P3D.Extensions;

public static class StreamExtensions
{
	public static void ReadExactly(this Stream stream, byte[] buffer, int offset, int count)
	{
		while (count > 0)
		{
			var read = stream.Read(buffer, offset, count);

			if (read == 0)
				throw new EndOfStreamException("Unexpected end of stream");

			offset += read;
			count -= read;
		}
	}

	public static void ReadExactly(this Stream stream, byte[] buffer, int count)
	{
		int totalRead = 0;

		while (totalRead < count)
		{
			int read = stream.Read(buffer, totalRead, count - totalRead);

			if (read == 0)
				throw new EndOfStreamException("Unexpected end of stream");

			totalRead += read;
		}
	}
}
