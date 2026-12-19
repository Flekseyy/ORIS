using System.Collections.Concurrent;
using System.Reflection;

namespace RedDragonGame.Protocol.Serializate
{
    public static class PacketConverter
    {
        private sealed record PropertyMetadata(
            PropertyInfo Property,
            byte FieldId
        );
        // Кэш метаданных свойств для каждого типа
        private static readonly ConcurrentDictionary<Type, PropertyMetadata[]> PropertiesCache = new();
        
        
        /// <summary>
        /// Сериализует объект сообщения в пакет
        /// </summary>
        public static Packet Serialize(PacketType type, object obj, bool strict = false)
        {
            ArgumentNullException.ThrowIfNull(obj);

            var properties = GetProperties(obj.GetType());
            var packet = new Packet(type);

            foreach (var metadata in properties)
            {
                var value = metadata.Property.GetValue(obj);
                if (value is null)
                {
                    if (strict)
                    {
                        throw new InvalidOperationException($"Свойство '{metadata.Property.Name}' не может быть null");
                    }
                    continue;
                }

                byte[] contents = FieldValueCodec.Encode(
                    metadata.Property.PropertyType,
                    value
                );

                packet.AddField(
                    new PacketField(metadata.FieldId, contents)
                );
            }

            return packet;
        }
        
        /// <summary>
        /// Десериализует пакет в объект указанного типа
        /// </summary>
        public static T Deserialize<T>(
            Packet packet,
            bool strict = false)
        {
            ArgumentNullException.ThrowIfNull(packet);

            var properties = GetProperties(typeof(T));

            var instance = Activator.CreateInstance<T>();

            foreach (var metadata in properties)
            {
                var property = metadata.Property;
                var fieldId = metadata.FieldId;

                if (!packet.HasField(fieldId))
                {
                    if (strict)
                    {
                        throw new InvalidOperationException(
                            $"Field [{fieldId}] for property '{property.Name}' is missing."
                        );
                    }

                    continue;
                }

                var packetField = packet.GetField(fieldId);

                object value = FieldValueCodec.Decode(
                    property.PropertyType,
                    packetField.Contents
                );

                property.SetValue(instance, value);
            }

            return instance;
        }

        /// <summary>
        /// Возвращает свойства типа, отмеченные атрибутом FieldAndProp.
        /// Результат кэшируется.
        /// </summary>
        private static PropertyMetadata[] GetProperties(Type type)
        {
            return PropertiesCache.GetOrAdd(type, static currentType =>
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
                    var attribute = property.GetCustomAttribute<FieldAndPropAttribute>();

                    if (attribute == null)
                    {
                        continue;
                    }

                    // Индексаторы не поддерживаются
                    if (property.GetIndexParameters().Length != 0)
                    {
                        throw new InvalidOperationException(
                            $"Indexed property '{property.Name}' is not supported."
                        );
                    }

                    // Для сериализации необходимо чтение свойства
                    if (!property.CanRead)
                    {
                        throw new InvalidOperationException(
                            $"Property '{property.Name}' does not have a getter."
                        );
                    }

                    // Для десериализации необходимо изменение свойства
                    if (!property.CanWrite)
                    {
                        throw new InvalidOperationException(
                            $"Property '{property.Name}' does not have a setter."
                        );
                    }

                    // Проверяем уникальность идентификатора поля
                    if (!usedFieldIds.Add(attribute.FieldId))
                    {
                        throw new InvalidOperationException(
                            $"Field ID {attribute.FieldId} is used more than once in '{currentType.Name}'."
                        );
                    }

                    result.Add(
                        new PropertyMetadata(property, attribute.FieldId)
                    );
                }

                return result.ToArray();
            });
        }
    }
}
