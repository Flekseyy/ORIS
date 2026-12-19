using System.Buffers.Binary;

namespace RedDragonGame.Protocol
{
    public class Packet(PacketType type)
    {
        private const int FieldHeaderSize = 3;

        private readonly List<PacketField> _fields = [];
        
        /// <summary>
        /// Тип сообщения
        /// </summary>
        public PacketType Type { get; } = type;

        /// <summary>
        /// Поля пакета
        /// </summary>
        public IReadOnlyList<PacketField> Fields => _fields;
        
        /// <summary>
        /// Добавляет поле в пакет
        /// </summary>
        public void AddField(PacketField field)
        {
            ArgumentNullException.ThrowIfNull(field);

            if (HasField(field.FieldId))
            {
                throw new InvalidOperationException($"Поле с идентификатором {field.FieldId} уже существует в пакете");
            }
            _fields.Add(field);
        }


        /// <summary>
        /// Проверяет наличие поля по идентификатору
        /// </summary>
        public bool HasField(byte fieldId)
        {
            return _fields.Any(field => field.FieldId == fieldId);
        }
        
        /// <summary>
        /// Возвращает поле по идентификатору
        /// </summary>
        public PacketField GetField(byte fieldId)
        {
            return _fields.FirstOrDefault(field => field.FieldId == fieldId)
                   ?? throw new KeyNotFoundException($"Поле с идентификатором {fieldId} не найдено");
        }
        /// <summary>
        /// Сериализует тело пакета в массив байтов.
        /// Формат поля: FieldID (1 байт) + FieldSize (2 байта) + Contents
        /// </summary>
        public byte[] ToBytes()
        {
            var totalSize = _fields.Aggregate(0, (current, field) => checked(current + FieldHeaderSize + field.FieldSize));

            var result = new byte[totalSize];
            var offset = 0;

            foreach (var field in _fields)
            {
                result[offset] = field.FieldId;
                offset++;

                BinaryPrimitives.WriteUInt16LittleEndian(
                    result.AsSpan(offset, sizeof(ushort)),
                    field.FieldSize
                );

                offset += sizeof(ushort);

                field.Contents.CopyTo(result, offset);
                offset += field.FieldSize;
            }

            return result;
        }

        /// <summary>
        /// Десериализует тело пакета из массива байтов
        /// </summary>
        public static Packet FromBytes(PacketType type, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);

            var packet = new Packet(type);
            var offset = 0;

            while (offset < data.Length)
            {
                if (data.Length - offset < FieldHeaderSize)
                {
                    throw new InvalidDataException(
                        "Тело пакета содержит неполный заголовок поля"
                    );
                }

                var fieldId = data[offset];
                offset++;

                var fieldSize = BinaryPrimitives.ReadUInt16LittleEndian(
                    data.AsSpan(offset, sizeof(ushort))
                );

                offset += sizeof(ushort);
                
                if (data.Length - offset < fieldSize)
                {
                    throw new InvalidDataException(
                        $"Недостаточно данных для поля {fieldId}" +
                        $"Ожидалось: {fieldSize} байт"
                    );
                }

                var contents = data.AsSpan(offset, fieldSize).ToArray();
                offset += fieldSize;

                packet.AddField(new PacketField(fieldId, contents));
            }

            return packet;
        }
      
    }
}
