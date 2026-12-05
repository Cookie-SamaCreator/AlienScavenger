using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

public readonly struct WreckWorldIdentity : IEquatable<WreckWorldIdentity>
{
    public int Seed { get; }
    public string ConfigId { get; }
    public string GeneratorAlgorithmVersion { get; }
    public string ContentVersion { get; }

    public WreckWorldIdentity(
        int seed,
        string configId,
        string generatorAlgorithmVersion,
        string contentVersion)
    {
        Seed = seed;
        ConfigId = NormalizeRequired(configId, nameof(configId));
        GeneratorAlgorithmVersion =
            NormalizeRequired(generatorAlgorithmVersion, nameof(generatorAlgorithmVersion));
        ContentVersion =
            NormalizeRequired(contentVersion, nameof(contentVersion));
    }

    public bool Equals(WreckWorldIdentity other)
    {
        return Seed == other.Seed &&
               StringComparer.Ordinal.Equals(ConfigId, other.ConfigId) &&
               StringComparer.Ordinal.Equals(
                   GeneratorAlgorithmVersion,
                   other.GeneratorAlgorithmVersion) &&
               StringComparer.Ordinal.Equals(ContentVersion, other.ContentVersion);
    }

    public override bool Equals(object obj)
    {
        return obj is WreckWorldIdentity other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + Seed;
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(ConfigId);
            hash = (hash * 31) +
                   StringComparer.Ordinal.GetHashCode(GeneratorAlgorithmVersion);
            hash = (hash * 31) +
                   StringComparer.Ordinal.GetHashCode(ContentVersion);
            return hash;
        }
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Identity value is required.", parameterName);
        return value.Trim().Normalize(NormalizationForm.FormC);
    }
}

public readonly struct WreckObjectIdentity : IEquatable<WreckObjectIdentity>
{
    public string GeneratorId { get; }
    public string LogicalKey { get; }
    public string StructuralFingerprint { get; }
    public bool HasStructuralFingerprint { get; }

    public WreckObjectIdentity(
        string generatorId,
        string logicalKey,
        string structuralFingerprint = null)
    {
        GeneratorId = NormalizeRequired(generatorId, nameof(generatorId));
        LogicalKey = NormalizeRequired(logicalKey, nameof(logicalKey));
        HasStructuralFingerprint = structuralFingerprint != null;
        StructuralFingerprint = HasStructuralFingerprint
            ? structuralFingerprint.Trim().Normalize(NormalizationForm.FormC)
            : string.Empty;
    }

    public bool Equals(WreckObjectIdentity other)
    {
        return StringComparer.Ordinal.Equals(GeneratorId, other.GeneratorId) &&
               StringComparer.Ordinal.Equals(LogicalKey, other.LogicalKey) &&
               HasStructuralFingerprint == other.HasStructuralFingerprint &&
               StringComparer.Ordinal.Equals(
                   StructuralFingerprint,
                   other.StructuralFingerprint);
    }

    public override bool Equals(object obj)
    {
        return obj is WreckObjectIdentity other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(GeneratorId);
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(LogicalKey);
            hash = (hash * 31) + (HasStructuralFingerprint ? 1 : 0);
            hash = (hash * 31) +
                   StringComparer.Ordinal.GetHashCode(StructuralFingerprint);
            return hash;
        }
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Identity value is required.", parameterName);
        return value.Trim().Normalize(NormalizationForm.FormC);
    }
}

public sealed class WreckCanonicalIdentity
{
    public const string IdentityFormatVersion = "2";

    private readonly string _canonicalText;

    public string CanonicalText => _canonicalText;
    public WreckObjectIdentity ObjectIdentity { get; }
    public string LogicalKey => ObjectIdentity.LogicalKey;

    public WreckCanonicalIdentity(
        WreckWorldIdentity world,
        WreckObjectIdentity objectIdentity)
    {
        if (world.ConfigId == null)
            throw new ArgumentException(
                "WorldIdentity must be initialized.",
                nameof(world));
        if (objectIdentity.LogicalKey == null)
            throw new ArgumentException(
                "ObjectIdentity must be initialized.",
                nameof(objectIdentity));

        ObjectIdentity = objectIdentity;
        StringBuilder builder = new StringBuilder(256);
        AppendField(builder, "IFV", IdentityFormatVersion);
        AppendField(builder, "SEED", world.Seed.ToString(
            CultureInfo.InvariantCulture));
        AppendField(builder, "CONFIG", world.ConfigId);
        AppendField(builder, "ALGORITHM", world.GeneratorAlgorithmVersion);
        AppendField(builder, "CONTENT", world.ContentVersion);
        AppendField(builder, "GENERATOR", objectIdentity.GeneratorId);
        AppendField(builder, "KEY", objectIdentity.LogicalKey);
        AppendField(
            builder,
            "STRUCTURE_PRESENT",
            objectIdentity.HasStructuralFingerprint ? "1" : "0");
        AppendField(builder, "STRUCTURE", objectIdentity.StructuralFingerprint);
        _canonicalText = builder.ToString();
    }

    private static void AppendField(
        StringBuilder builder,
        string name,
        string value)
    {
        if (value == null)
            value = string.Empty;

        string normalizedName =
            name.Trim().Normalize(NormalizationForm.FormC);
        string normalizedValue =
            value.Trim().Normalize(NormalizationForm.FormC);
        builder.Append(normalizedName.Length
            .ToString(CultureInfo.InvariantCulture));
        builder.Append(':');
        builder.Append(normalizedName);
        builder.Append(normalizedValue.Length
            .ToString(CultureInfo.InvariantCulture));
        builder.Append(':');
        builder.Append(normalizedValue);
        builder.Append('|');
    }
}

public readonly struct InstanceId : IEquatable<InstanceId>,
    IComparable<InstanceId>
{
    public const string Prefix = "iid";
    private readonly string _value;

    public string Value => _value;
    public bool IsValid => IsValidText(_value);

    private InstanceId(string value)
    {
        _value = value;
    }

    public static InstanceId FromCanonicalIdentity(
        WreckCanonicalIdentity canonicalIdentity)
    {
        if (canonicalIdentity == null)
            throw new ArgumentNullException(nameof(canonicalIdentity));

        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = Encoding.UTF8.GetBytes(
                canonicalIdentity.CanonicalText);
            byte[] hash = sha.ComputeHash(bytes);
            StringBuilder result = new StringBuilder(Prefix.Length + 65);
            result.Append(Prefix);
            result.Append(':');
            result.Append("1:");
            for (int i = 0; i < hash.Length; i++)
                result.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
            return new InstanceId(result.ToString());
        }
    }

    public static bool TryParse(string text, out InstanceId result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string value = text.Trim();
        if (!IsValidText(value))
            return false;

        result = new InstanceId(value);
        return true;
    }

    public static InstanceId Parse(string text)
    {
        if (!TryParse(text, out InstanceId result))
            throw new ArgumentException("Invalid InstanceId.", nameof(text));
        return result;
    }

    public string ToSerializedString()
    {
        if (!IsValidText(_value))
            throw new InvalidOperationException("InstanceId is not initialized.");
        return _value;
    }

    private static bool IsValidText(string value)
    {
        if (value.Length != 70 ||
            !value.StartsWith("iid:1:", StringComparison.Ordinal))
        {
            return false;
        }

        for (int i = 6; i < value.Length; i++)
        {
            char character = value[i];
            bool hex = (character >= '0' && character <= '9') ||
                       (character >= 'a' && character <= 'f');
            if (!hex)
                return false;
        }
        return true;
    }

    public bool Equals(InstanceId other)
    {
        return StringComparer.Ordinal.Equals(_value, other._value);
    }

    public override bool Equals(object obj)
    {
        return obj is InstanceId other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _value == null
            ? 0
            : StringComparer.Ordinal.GetHashCode(_value);
    }

    public override string ToString()
    {
        return _value ?? string.Empty;
    }

    public int CompareTo(InstanceId other)
    {
        return StringComparer.Ordinal.Compare(_value, other._value);
    }

    public static bool operator ==(InstanceId left, InstanceId right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(InstanceId left, InstanceId right)
    {
        return !left.Equals(right);
    }
}
