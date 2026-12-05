using System.Buffers.Binary;

namespace Astm.Protocol.Modbus;

public enum ModbusFloatOrder { BigEndian, LittleEndian, WordSwap, ByteSwapInWords }

public static class ModbusFloat
{
    /// <summary>Interprets one IEEE-754 binary32 as carried by two Modbus registers.</summary>
    public static float ReadSingle(ReadOnlySpan<byte> bytes, ModbusFloatOrder order)
    {
        if (bytes.Length != 4) throw new ArgumentException("modbus.float.length", nameof(bytes));
        return order switch
        {
            ModbusFloatOrder.BigEndian => BinaryPrimitives.ReadSingleBigEndian(bytes),
            ModbusFloatOrder.LittleEndian => BinaryPrimitives.ReadSingleLittleEndian(bytes),
            ModbusFloatOrder.WordSwap => BitConverter.Int32BitsToSingle(
                (BinaryPrimitives.ReadUInt16BigEndian(bytes[2..]) << 16) | BinaryPrimitives.ReadUInt16BigEndian(bytes)),
            ModbusFloatOrder.ByteSwapInWords => BitConverter.Int32BitsToSingle(
                (BinaryPrimitives.ReadUInt16LittleEndian(bytes) << 16) | BinaryPrimitives.ReadUInt16LittleEndian(bytes[2..])),
            _ => throw new ArgumentOutOfRangeException(nameof(order))
        };
    }
}
