using ProtoBuf;

namespace CsharpOtelDemo;

[ProtoContract]
public class ExportLogsServiceRequest
{
    [ProtoMember(1)] public List<ResourceLogs> ResourceLogs { get; set; } = new();
}

[ProtoContract]
public class ResourceLogs
{
    [ProtoMember(1)] public Resource? Resource { get; set; }
    [ProtoMember(2)] public List<ScopeLogs> ScopeLogs { get; set; } = new();
}

[ProtoContract]
public class Resource
{
    [ProtoMember(1)] public List<KeyValue> Attributes { get; set; } = new();
}

[ProtoContract]
public class ScopeLogs
{
    [ProtoMember(1)] public InstrumentationScope? Scope { get; set; }
    [ProtoMember(2)] public List<LogRecord> LogRecords { get; set; } = new();
}

[ProtoContract]
public class InstrumentationScope
{
    [ProtoMember(1)] public string? Name { get; set; }
}

[ProtoContract]
public class LogRecord
{
    [ProtoMember(1)] public ulong TimeUnixNano { get; set; }
    [ProtoMember(2)] public string? SeverityText { get; set; }
    [ProtoMember(3)] public AnyValue? Body { get; set; }
    [ProtoMember(4)] public List<KeyValue> Attributes { get; set; } = new();
}

[ProtoContract]
public class KeyValue
{
    [ProtoMember(1)] public string? Key { get; set; }
    [ProtoMember(2)] public AnyValue? Value { get; set; }
}

[ProtoContract]
public class AnyValue
{
    [ProtoMember(1)] public string? StringValue { get; set; }
}
