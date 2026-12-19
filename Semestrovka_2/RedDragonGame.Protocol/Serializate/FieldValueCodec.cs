using System.Buffers.Binary;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text;

namespace RedDragonGame.Protocol.Serializate;

public static class FieldValueCodec
    {
        private const int MaxCollectionCount = 100_000;
        private const int MaxEncodedValueSize = ushort.MaxValue;
        private const int FieldHeaderSize = 3;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        
        private static readonly ConcurrentDictionary<Type, PropertyMetadata[]> PropertiesCache = new();

        private sealed record PropertyMetadata(
            PropertyInfo Property,
            byte FieldId
        );
        /// <summary>
        /// Преобразует значение в массив байтов
        /// </summary>
        public static byte[] Encode(Type type, object value)
        {
            ArgumentNullException.ThrowIfNull(type);
            ArgumentNullException.ThrowIfNull(value);
            byte[] result;
            if (type.IsEnum)
            {
                var underlyingType = Enum.GetUnderlyingType(type);

                var underlyingValue = Convert.ChangeType(
                    value,
                    underlyingType
                );

                result = Encode(underlyingType, underlyingValue);
            }
            
            else if (type == typeof(string))
            {
                result = Utf8.GetBytes((string)value);
            }
            else if (IsSupportedPrimitive(type))
            {
                result = EncodePrimitive(type, value);
            }
            else if (IsList(type))
            {
                result = EncodeList(type, (IList)value);
            }
            else
            {
                result = EncodeObject(type, value);
            }

            EnsureMaxSize(result.Length);

            return result;
        }

       /// <summary>
        /// Восстанавливает значение C# из массива байтов
        /// </summary>
        public static object Decode(Type type, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(type);
            ArgumentNullException.ThrowIfNull(data);

            EnsureMaxSize(data.Length);

            if (type.IsEnum)
            {
                var underlyingType = Enum.GetUnderlyingType(type);

                var value = Decode(underlyingType, data);

                return Enum.ToObject(type, value);
            }

            if (type == typeof(string))
            {
                return Utf8.GetString(data);
            }

            if (IsSupportedPrimitive(type))
            {
                return DecodePrimitive(type, data);
            }

            if (IsList(type))
            {
                return DecodeList(type, data);
            }

            return DecodeObject(type, data);
        }

        private static bool IsSupportedPrimitive(Type type)
        {
            return type == typeof(byte) ||
                   type == typeof(sbyte) ||
                   type == typeof(bool) ||
                   type == typeof(short) ||
                   type == typeof(ushort) ||
                   type == typeof(int) ||
                   type == typeof(uint) ||
                   type == typeof(long) ||
                   type == typeof(ulong) ||
                   type == typeof(float) ||
                   type == typeof(double) ||
                   type == typeof(char);
        }

        private static byte[] EncodePrimitive(Type type, object value)
        {
            if (type == typeof(byte))
            {
                return [(byte)value];
            }

            if (type == typeof(sbyte))
            {
                return [(byte)(sbyte)value];
            }

            if (type == typeof(bool))
            {
                return [(bool)value ? (byte)1 : (byte)0];
            }

            if (type == typeof(short))
            {
                var result = new byte[sizeof(short)];

                BinaryPrimitives.WriteInt16LittleEndian(
                    result,
                    (short)value
                );

                return result;
            }

            if (type == typeof(ushort))
            {
                var result = new byte[sizeof(ushort)];

                BinaryPrimitives.WriteUInt16LittleEndian(
                    result,
                    (ushort)value
                );

                return result;
            }

            if (type == typeof(int))
            {
                var result = new byte[sizeof(int)];

                BinaryPrimitives.WriteInt32LittleEndian(
                    result,
                    (int)value
                );

                return result;
            }

            if (type == typeof(uint))
            {
                var result = new byte[sizeof(uint)];

                BinaryPrimitives.WriteUInt32LittleEndian(
                    result,
                    (uint)value
                );

                return result;
            }

            if (type == typeof(long))
            {
                var result = new byte[sizeof(long)];

                BinaryPrimitives.WriteInt64LittleEndian(
                    result,
                    (long)value
                );

                return result;
            }

            if (type == typeof(ulong))
            {
                var result = new byte[sizeof(ulong)];

                BinaryPrimitives.WriteUInt64LittleEndian(
                    result,
                    (ulong)value
                );

                return result;
            }

            if (type == typeof(float))
            {
               var bits = BitConverter.SingleToInt32Bits((float)value);

                var result = new byte[sizeof(float)];

                BinaryPrimitives.WriteInt32LittleEndian(
                    result,
                    bits
                );

                return result;
            }

            if (type == typeof(double))
            {
                var bits = BitConverter.DoubleToInt64Bits((double)value);

                var result = new byte[sizeof(double)];

                BinaryPrimitives.WriteInt64LittleEndian(
                    result,
                    bits
                );

                return result;
            }

            if (type == typeof(char))
            {
                var result = new byte[sizeof(char)];

                BinaryPrimitives.WriteUInt16LittleEndian(
                    result,
                    (char)value
                );

                return result;
            }

            throw new NotSupportedException(
                $"Тип {type.Name} не поддерживается."
            );
        }

        private static object DecodePrimitive(Type type, byte[] data)
        {
            if (type == typeof(byte))
            {
                EnsureLength(data, sizeof(byte));

                return data[0];
            }

            if (type == typeof(sbyte))
            {
                EnsureLength(data, sizeof(sbyte));

                return unchecked((sbyte)data[0]);
            }

            if (type == typeof(bool))
            {
                EnsureLength(data, sizeof(byte));

                if (data[0] > 1)
                {
                    throw new InvalidDataException(
                        "Некорректное значение bool."
                    );
                }

                return data[0] == 1;
            }

            if (type == typeof(short))
            {
                EnsureLength(data, sizeof(short));

                return BinaryPrimitives.ReadInt16LittleEndian(data);
            }

            if (type == typeof(ushort))
            {
                EnsureLength(data, sizeof(ushort));

                return BinaryPrimitives.ReadUInt16LittleEndian(data);
            }

            if (type == typeof(int))
            {
                EnsureLength(data, sizeof(int));

                return BinaryPrimitives.ReadInt32LittleEndian(data);
            }

            if (type == typeof(uint))
            {
                EnsureLength(data, sizeof(uint));

                return BinaryPrimitives.ReadUInt32LittleEndian(data);
            }

            if (type == typeof(long))
            {
                EnsureLength(data, sizeof(long));

                return BinaryPrimitives.ReadInt64LittleEndian(data);
            }

            if (type == typeof(ulong))
            {
                EnsureLength(data, sizeof(ulong));

                return BinaryPrimitives.ReadUInt64LittleEndian(data);
            }

            if (type == typeof(float))
            {
                EnsureLength(data, sizeof(float));

                int bits = BinaryPrimitives.ReadInt32LittleEndian(data);

                return BitConverter.Int32BitsToSingle(bits);
            }

            if (type == typeof(double))
            {
                EnsureLength(data, sizeof(double));

                long bits = BinaryPrimitives.ReadInt64LittleEndian(data);

                return BitConverter.Int64BitsToDouble(bits);
            }

            if (type == typeof(char))
            {
                EnsureLength(data, sizeof(char));

                return (char)BinaryPrimitives.ReadUInt16LittleEndian(data);
            }

            throw new NotSupportedException(
                $"Тип {type.Name} не поддерживается."
            );
        }
        
        private static bool IsList(Type type)
        {
            return type.IsGenericType &&
                   type.GetGenericTypeDefinition() == typeof(List<>);
        }

        private static byte[] EncodeList(Type type, IList values)
        {
            if (values.Count > MaxCollectionCount)
            {
                throw new InvalidDataException(
                    $"Количество элементов списка превышает {MaxCollectionCount}."
                );
            }

            var elementType = type.GetGenericArguments()[0];

            using var stream = new MemoryStream();
            
            WriteInt32(stream, values.Count);

            foreach (object? item in values)
            {
                if (item == null)
                {
                    throw new InvalidOperationException(
                        "Список не может содержать null-элементы."
                    );
                }
                
                var elementData = Encode(elementType, item);
               
                WriteInt32(stream, elementData.Length);
                
                stream.Write(elementData);

                EnsureMaxSize(stream.Length);
            }

            return stream.ToArray();
        }

        private static object DecodeList(Type type, byte[] data)
        {
            var elementType = type.GetGenericArguments()[0];

            var offset = 0;
            
            var count = ReadInt32(data, ref offset);

            if (count < 0 || count > MaxCollectionCount)
            {
                throw new InvalidDataException(
                    $"Некорректное количество элементов: {count}."
                );
            }
            
            var result = (IList)Activator.CreateInstance(type)!;

            for (var i = 0; i < count; i++)
            {
              
                var elementSize = ReadInt32(data, ref offset);

                if (elementSize < 0)
                {
                    throw new InvalidDataException(
                        "Размер элемента списка не может быть отрицательным."
                    );
                }

                EnsureRemaining(data, offset, elementSize);
                
                var elementData = data
                    .AsSpan(offset, elementSize)
                    .ToArray();

                offset += elementSize;
                
                var element = Decode(elementType, elementData);

                result.Add(element);
            }
            
            if (offset != data.Length)
            {
                throw new InvalidDataException(
                    "Список содержит лишние байты."
                );
            }

            return result;
        }

        private static byte[] EncodeObject(Type type, object value)
        {
            var properties = GetProperties(type);

            using var stream = new MemoryStream();

            foreach (var metadata in properties)
            {
                var property = metadata.Property;

                var propertyValue = property.GetValue(value);

                if (propertyValue == null)
                {
                    throw new InvalidOperationException(
                        $"Свойство '{property.Name}' не может быть null."
                    );
                }

                var contents = Encode(
                    property.PropertyType,
                    propertyValue
                );

                if (contents.Length > ushort.MaxValue)
                {
                    throw new InvalidDataException(
                        $"Свойство '{property.Name}' слишком большое."
                    );
                }
                
                stream.WriteByte(metadata.FieldId);
                
                // ReSharper disable once StackAllocInsideLoop
                Span<byte> sizeBuffer = stackalloc byte[sizeof(ushort)];

                BinaryPrimitives.WriteUInt16LittleEndian(
                    sizeBuffer,
                    (ushort)contents.Length
                );

                stream.Write(sizeBuffer);
                
                stream.Write(contents);

                EnsureMaxSize(stream.Length);
            }

            return stream.ToArray();
        }

        private static object DecodeObject(Type type, byte[] data)
        {
            var properties = GetProperties(type);

            object instance;

            try
            {
                instance = Activator.CreateInstance(
                    type,
                    nonPublic: true
                ) ?? throw new InvalidOperationException(
                    $"Не удалось создать экземпляр {type.Name}."
                );
            }
            catch (MissingMethodException exception)
            {
                throw new InvalidOperationException(
                    $"Тип {type.Name} должен иметь конструктор без параметров.",
                    exception
                );
            }
            
            var propertiesById = properties.ToDictionary(
                metadata => metadata.FieldId
            );

            var usedFieldIds = new HashSet<byte>();

           var offset = 0;

            while (offset < data.Length)
            {
                EnsureRemaining(data, offset, FieldHeaderSize);
                
                var fieldId = data[offset];
                offset++;
                
                var fieldSize = BinaryPrimitives.ReadUInt16LittleEndian(
                    data.AsSpan(offset, sizeof(ushort))
                );

                offset += sizeof(ushort);
                
                EnsureRemaining(data, offset, fieldSize);
                
                if (!usedFieldIds.Add(fieldId))
                {
                    throw new InvalidDataException(
                        $"Поле с идентификатором {fieldId} повторяется."
                    );
                }
                
                var contents = data
                    .AsSpan(offset, fieldSize)
                    .ToArray();

                offset += fieldSize;
                
                if (!propertiesById.TryGetValue(
                        fieldId,
                        out var metadata))
                {
                    continue;
                }

                var property = metadata.Property;
                
                var value = Decode(
                    property.PropertyType,
                    contents
                );

                property.SetValue(instance, value);
            }

            return instance;
        }
        private static PropertyMetadata[] GetProperties(Type type)
        {
            return PropertiesCache.GetOrAdd(type, currentType =>
            {
                var properties = currentType.GetProperties(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic
                );

                var result = new List<PropertyMetadata>();

                var usedFieldIds = new HashSet<byte>();

                foreach (var property in properties)
                {
                    var attribute =
                        property.GetCustomAttribute<FieldAndPropAttribute>();

                    if (attribute == null)
                    {
                        continue;
                    }
                    
                    if (property.GetIndexParameters().Length != 0)
                    {
                        throw new InvalidOperationException(
                            $"Свойство '{property.Name}' не должно быть индексатором."
                        );
                    }
                    
                    if (!property.CanRead)
                    {
                        throw new InvalidOperationException(
                            $"У свойства '{property.Name}' отсутствует getter."
                        );
                    }
                    
                    if (!property.CanWrite)
                    {
                        throw new InvalidOperationException(
                            $"У свойства '{property.Name}' отсутствует setter."
                        );
                    }
                    
                    if (!usedFieldIds.Add(attribute.FieldId))
                    {
                        throw new InvalidOperationException(
                            $"FieldID {attribute.FieldId} используется повторно в {currentType.Name}."
                        );
                    }

                    result.Add(
                        new PropertyMetadata(
                            property,
                            attribute.FieldId
                        )
                    );
                }

                return result.ToArray();
            });
        }
        
        private static void WriteInt32(Stream stream, int value)
        {
            Span<byte> buffer = stackalloc byte[sizeof(int)];

            BinaryPrimitives.WriteInt32LittleEndian(
                buffer,
                value
            );

            stream.Write(buffer);
        }

        private static int ReadInt32(byte[] data, ref int offset)
        {
            EnsureRemaining(data, offset, sizeof(int));

            var value = BinaryPrimitives.ReadInt32LittleEndian(
                data.AsSpan(offset, sizeof(int))
            );

            offset += sizeof(int);

            return value;
        }

        private static void EnsureLength(byte[] data, int expectedLength)
        {
            if (data.Length != expectedLength)
            {
                throw new InvalidDataException(
                    $"Неверная длина значения. " +
                    $"Ожидалось: {expectedLength}, получено: {data.Length}."
                );
            }
        }

        private static void EnsureRemaining(
            byte[] data,
            int offset,
            int requiredLength)
        {
            if (offset < 0 ||
                requiredLength < 0 ||
                offset > data.Length - requiredLength)
            {
                throw new InvalidDataException(
                    "Недостаточно данных для чтения значения."
                );
            }
        }

        private static void EnsureMaxSize(long size)
        {
            if (size > MaxEncodedValueSize)
            {
                throw new InvalidDataException(
                    $"Размер значения превышает {MaxEncodedValueSize} байт."
                );
            }
        }
    }
    