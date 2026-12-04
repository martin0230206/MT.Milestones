using System;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Validation;

namespace MT.Milestones;

/// <summary>將實體主鍵轉成里程碑儲存和查詢共用的固定格式。</summary>
public static class MilestoneEntityId
{
    private static readonly Encoding KeyEncoding = new UTF8Encoding(false, true);

    /// <summary>
    /// 以不變文化格式化單一鍵。複合鍵依主鍵順序與長度編碼為帶版本前綴的 SHA-256 Base64URL 值。
    /// </summary>
    /// <param name="entity">提供主鍵的業務實體。</param>
    /// <returns>可直接用於時間軸查詢的識別值。</returns>
    /// <exception cref="ArgumentNullException">實體為空。</exception>
    /// <exception cref="AbpValidationException">主鍵缺失、格式不支援或超過長度限制。</exception>
    public static string Format(IEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var keys = entity.GetKeys();
        var id = keys.Length switch
        {
            0 => throw MilestoneInput.Invalid("實體至少須有一個主鍵。", "entityId"),
            1 => FormatKey(keys[0]),
            _ => FormatCompositeKey(keys)
        };

        return MilestoneInput.Required(id, MilestoneConsts.MaxEntityIdLength, "entityId");
    }

    /// <summary>將各鍵的 UTF-8 位元組長度及內容依原順序加入雜湊。</summary>
    /// <param name="keys">原始主鍵的各項成分。</param>
    /// <returns>帶有格式版本前綴的 SHA-256 Base64URL 識別值。</returns>
    /// <exception cref="AbpValidationException">任一成分為空、型別不支援或無法以 UTF-8 表示。</exception>
    private static string FormatCompositeKey(object?[] keys)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[sizeof(int)];
        foreach (var key in keys)
        {
            byte[] bytes;
            try
            {
                bytes = KeyEncoding.GetBytes(FormatKey(key));
            }
            catch (EncoderFallbackException)
            {
                throw MilestoneInput.Invalid("實體主鍵成分無法以 UTF-8 表示。", "entityId");
            }

            BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
            hash.AppendData(length);
            hash.AppendData(bytes);
        }

        return "c1:" + Base64Url.EncodeToString(hash.GetHashAndReset());
    }

    /// <summary>將單一主鍵成分轉成不受執行文化影響的文字。</summary>
    /// <param name="key">要轉換的主鍵成分。</param>
    /// <returns>主鍵成分的固定文字格式。</returns>
    /// <exception cref="AbpValidationException">主鍵成分為空或型別不支援。</exception>
    private static string FormatKey(object? key)
    {
        return key switch
        {
            string value => value,
            byte[] value => Base64Url.EncodeToString(value),
            Guid value => value.ToString("D"),
            DateTime value => value.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff", CultureInfo.InvariantCulture),
            DateTimeOffset value => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            decimal value => value.ToString("G29", CultureInfo.InvariantCulture),
            IFormattable value => value.ToString(null, CultureInfo.InvariantCulture),
            null => throw MilestoneInput.Invalid("實體主鍵成分不能為空。", "entityId"),
            _ => throw MilestoneInput.Invalid("實體主鍵型別必須可用不變文化表示。", "entityId")
        };
    }
}
