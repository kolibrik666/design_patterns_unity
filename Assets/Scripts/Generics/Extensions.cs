using System;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class Extensions
{
    public static async UniTask RunOnMainThread(Action action)
    {
        await UniTask.SwitchToMainThread();
        action?.Invoke();
        await UniTask.SwitchToThreadPool();
    }
    
    // Represents a Serializable Guid with 4 parts
    public static SerializableGuid ToSerializableGuid(this Guid systemGuid) {
        byte[] bytes = systemGuid.ToByteArray();
        return new SerializableGuid(
            BitConverter.ToUInt32(bytes, 0),
            BitConverter.ToUInt32(bytes, 4),
            BitConverter.ToUInt32(bytes, 8),
            BitConverter.ToUInt32(bytes, 12)
        );
    }

    // Converts a SerializableGuid to a System.Guid
    public static Guid ToSystemGuid(this SerializableGuid serializableGuid) {
        byte[] bytes = new byte[16];
        Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part1), 0, bytes, 0, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part2), 0, bytes, 4, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part3), 0, bytes, 8, 4);
        Buffer.BlockCopy(BitConverter.GetBytes(serializableGuid.Part4), 0, bytes, 12, 4);
        return new Guid(bytes);
    }
    
    // Writes a SerializableGuid to a BinaryWriter
    public static void Write(this BinaryWriter writer, SerializableGuid guid) {
        writer.Write(guid.Part1);
        writer.Write(guid.Part2);
        writer.Write(guid.Part3);
        writer.Write(guid.Part4);
    }
    
    // Reads a SerializableGuid from a BinaryReader
    public static SerializableGuid Read(this BinaryReader reader) {
        return new SerializableGuid(reader.ReadUInt32(), reader.ReadUInt32(), reader.ReadUInt32(), reader.ReadUInt32());
    }
}

public static class BuildableRotationExtensions
{
    public static BuildableRotation GetNext(this BuildableRotation rotation)
    {
        return (BuildableRotation)(((int)rotation + 90) % 360);
    }

    public static Vector2Int RotateSize(this BuildableRotation rotation, Vector2Int originalSize)
    {
        return rotation is BuildableRotation.North or BuildableRotation.South 
            ? originalSize 
            : new Vector2Int(originalSize.y, originalSize.x);
    }

    public static Vector3 ToEulerAngles(this BuildableRotation rotation)
    {
        return new Vector3(0, (int)rotation, 0);
    }
    
    public static Vector2Int RotateOffset(this BuildableRotation rotation, Vector2Int offset, Vector2Int originalSize)
    {
        return rotation switch
        {
            BuildableRotation.North => offset,
            BuildableRotation.East => new Vector2Int(originalSize.y - 1 - offset.y, offset.x),
            BuildableRotation.South => new Vector2Int(originalSize.x - 1 - offset.x, originalSize.y - 1 - offset.y),
            BuildableRotation.West => new Vector2Int(offset.y, originalSize.x - 1 - offset.x),
            _ => offset
        };
    }
    
    public static Vector2Int GetPivotPositionOffset(this BuildableRotation rotation, Vector2Int originalSize)
    {
        return rotation switch
        {
            BuildableRotation.North => new Vector2Int(originalSize.x / 2, 0),
            BuildableRotation.East => new Vector2Int(0, originalSize.x / 2),
            BuildableRotation.South => new Vector2Int(originalSize.x / 2, originalSize.y),
            BuildableRotation.West => new Vector2Int(originalSize.y, originalSize.x / 2),
            _ => Vector2Int.zero
        };
    }


}