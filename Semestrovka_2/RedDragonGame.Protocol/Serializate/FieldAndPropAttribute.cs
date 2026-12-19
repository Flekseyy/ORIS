namespace RedDragonGame.Protocol.Serializate
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class FieldAndPropAttribute(byte fieldId) : Attribute
    {
        public byte FieldId { get; } = fieldId;
    }
}
