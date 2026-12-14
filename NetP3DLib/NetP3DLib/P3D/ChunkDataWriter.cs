using System;
using System.Drawing;
using System.Numerics;
using System.Text;
using NetP3DLib.Numerics;
using NetP3DLib.P3D.Exceptions;
using NetP3DLib.P3D.Extensions;

namespace NetP3DLib.P3D;

/// <summary>
/// Writes chunk data directly into a single preallocated byte array.
/// </summary>
internal struct ChunkDataWriter
{
	private byte[] _buffer;
	private int _position;

	public ChunkDataWriter(int capacity)
	{
		_buffer = new byte[capacity];
		_position = 0;
	}

	public void Add(byte value) => Write(value);

	public void AddRange(byte[] values)
	{
		if (values is null)
			throw new ArgumentNullException(nameof(values));

		EnsureCapacity(values.Length);
		Buffer.BlockCopy(values, 0, _buffer, _position, values.Length);
		_position += values.Length;
	}

	public readonly byte[] ToArray()
	{
		if (_position == _buffer.Length)
			return _buffer;

		var result = new byte[_position];
		Buffer.BlockCopy(_buffer, 0, result, 0, _position);
		return result;
	}

	public void Write(byte value)
	{
		EnsureCapacity(1);
		_buffer[_position++] = value;
	}

	public void Write(bool value) => WriteRaw(value);
	public void Write(char value) => WriteRaw(value);
	public void Write(short value) => WriteRaw(value);
	public void Write(ushort value) => WriteRaw(value);
	public void Write(int value) => WriteRaw(value);
	public void Write(uint value) => WriteRaw(value);
	public void Write(long value) => WriteRaw(value);
	public void Write(ulong value) => WriteRaw(value);
	public void Write(float value) => WriteRaw(value);
	public void Write(double value) => WriteRaw(value);

	private unsafe void WriteRaw<T>(T value) where T : unmanaged
	{
		int size = sizeof(T);
		EnsureCapacity(size);

		fixed (byte* destination = &_buffer[_position])
			*(T*)destination = value;

		_position += size;
	}

	private unsafe void WriteRawNoEnsure<T>(T value) where T : unmanaged
	{
		fixed (byte* destination = &_buffer[_position])
			*(T*)destination = value;

		_position += sizeof(T);
	}

	public void Write(Color value) => Write(value.ToArgb());

	public void Write(Vector2 value)
	{
		EnsureCapacity(sizeof(float) * 2);

		WriteRawNoEnsure(value.X);
		WriteRawNoEnsure(value.Y);
	}

	public void Write(Vector3 value)
	{
		EnsureCapacity(sizeof(float) * 3);

		WriteRawNoEnsure(value.X);
		WriteRawNoEnsure(value.Y);
		WriteRawNoEnsure(value.Z);
	}

	public void Write(Vector4 value)
	{
		EnsureCapacity(sizeof(float) * 4);

		WriteRawNoEnsure(value.W);
		WriteRawNoEnsure(value.X);
		WriteRawNoEnsure(value.Y);
		WriteRawNoEnsure(value.Z);
	}

	public void Write(Quaternion value)
	{
		EnsureCapacity(sizeof(float) * 4);

		WriteRawNoEnsure(value.W);
		WriteRawNoEnsure(value.X);
		WriteRawNoEnsure(value.Y);
		WriteRawNoEnsure(value.Z);
	}

	public void Write(Matrix3x2 value)
	{
		EnsureCapacity(sizeof(float) * 6);

		WriteRawNoEnsure(value.M11);
		WriteRawNoEnsure(value.M12);
		WriteRawNoEnsure(value.M21);
		WriteRawNoEnsure(value.M22);
		WriteRawNoEnsure(value.M31);
		WriteRawNoEnsure(value.M32);
	}

	public void Write(SymmetricMatrix3x3 value)
	{
		EnsureCapacity(sizeof(float) * 6);

		WriteRawNoEnsure(value.XX);
		WriteRawNoEnsure(value.XY);
		WriteRawNoEnsure(value.XZ);
		WriteRawNoEnsure(value.YY);
		WriteRawNoEnsure(value.YZ);
		WriteRawNoEnsure(value.ZZ);
	}

	public void Write(Matrix4x4 value)
	{
		EnsureCapacity(sizeof(float) * 16);

		WriteRawNoEnsure(value.M11);
		WriteRawNoEnsure(value.M12);
		WriteRawNoEnsure(value.M13);
		WriteRawNoEnsure(value.M14);

		WriteRawNoEnsure(value.M21);
		WriteRawNoEnsure(value.M22);
		WriteRawNoEnsure(value.M23);
		WriteRawNoEnsure(value.M24);

		WriteRawNoEnsure(value.M31);
		WriteRawNoEnsure(value.M32);
		WriteRawNoEnsure(value.M33);
		WriteRawNoEnsure(value.M34);

		WriteRawNoEnsure(value.M41);
		WriteRawNoEnsure(value.M42);
		WriteRawNoEnsure(value.M43);
		WriteRawNoEnsure(value.M44);
	}

	public void WriteP3DString(string value)
	{
		int totalLength = checked((int)BinaryExtensions.GetP3DStringLength(value));
		int paddedLength = totalLength - 1;

		EnsureCapacity(totalLength);
		_buffer[_position] = (byte)paddedLength;

		Encoding.UTF8.GetBytes(value, 0, value.Length, _buffer, _position + 1);
		_position += totalLength;
	}

	public void WriteP3DLongString(string value)
	{
		int totalLength = checked((int)BinaryExtensions.GetP3DLongStringLength(value));
		int paddedLength = totalLength - sizeof(int);

		EnsureCapacity(totalLength);
		WriteRawNoEnsure(paddedLength);

		Encoding.UTF8.GetBytes(value, 0, value.Length, _buffer, _position);
		_position += totalLength - sizeof(int);
	}

	public void WriteFourCC(string value)
	{
		if (!value.IsValidFourCC())
			throw new InvalidP3DFourCCException(null, nameof(value), value);

		int c0 = value.Length > 0 ? value[0] : 0;
		int c1 = value.Length > 1 ? value[1] : 0;
		int c2 = value.Length > 2 ? value[2] : 0;
		int c3 = value.Length > 3 ? value[3] : 0;

		Write(c3 << 24 | c2 << 16 | c1 << 8 | c0);
	}

	private void EnsureCapacity(int additionalCapacity)
	{
		int requiredCapacity = checked(_position + additionalCapacity);
		if (requiredCapacity <= _buffer.Length)
			return;

		int newCapacity = _buffer.Length == 0 ? 4 : _buffer.Length * 2;
		if (newCapacity < 0 || newCapacity < requiredCapacity)
			newCapacity = requiredCapacity;

		Array.Resize(ref _buffer, newCapacity);
	}
}
