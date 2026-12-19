namespace RedDragonGame.Protocol
{
    public class PacketField
    {
        
        /// <summary>
        /// Максимальный размер содержимого поля в байтах
        /// </summary>
        private const int MaxContentsSize = ushort.MaxValue;
        /// <summary>
        /// Идентификатор поля
        /// </summary>
        public byte FieldId { get; set; }
        /// <summary>
        /// Размер содержимого поля в байтах
        /// </summary>
        public ushort FieldSize { get; set; }
        /// <summary>
        /// Содержимое поля
        /// </summary>
        public byte[] Contents { get; set; }
        
        public PacketField(byte fieldId, byte[] contents)
        {
            ArgumentNullException.ThrowIfNull(contents);

            if (contents.Length > MaxContentsSize)
            {
                throw new ArgumentOutOfRangeException(nameof(contents),
                    $"Размер содержимого поля не может превышать {MaxContentsSize} байт"
                );
            }

            FieldId = fieldId;
            FieldSize = (ushort)contents.Length;
            Contents = contents.ToArray();
        }
    }
}
