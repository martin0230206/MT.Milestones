using System.ComponentModel.DataAnnotations;
using Volo.Abp.Validation;

namespace MT.Milestones;

/// <summary>統一核心服務的文字欄位驗證與 ABP 驗證例外。</summary>
internal static class MilestoneInput
{
    /// <summary>驗證必填文字的內容與長度。</summary>
    /// <param name="value">要驗證的文字。</param>
    /// <param name="maxLength">允許的最大長度。</param>
    /// <param name="memberName">附於驗證結果的欄位名稱。</param>
    /// <returns>通過驗證的原值。</returns>
    /// <exception cref="AbpValidationException">欄位未填或長度超出限制。</exception>
    public static string Required(string? value, int maxLength, string memberName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Invalid("此欄位必須有值。", memberName);
        }

        Optional(value, maxLength, memberName);
        return value;
    }

    /// <summary>驗證選填文字的長度。</summary>
    /// <param name="value">要驗證的選填文字。</param>
    /// <param name="maxLength">允許的最大長度。</param>
    /// <param name="memberName">附於驗證結果的欄位名稱。</param>
    /// <returns>通過驗證的原值。</returns>
    /// <exception cref="AbpValidationException">文字長度超出限制。</exception>
    public static string? Optional(string? value, int maxLength, string memberName)
    {
        if (value?.Length > maxLength)
        {
            throw Invalid($"長度不得超過 {maxLength} 個字元。", memberName);
        }

        return value;
    }

    /// <summary>建立附帶欄位名稱與原因的 ABP 驗證例外。</summary>
    /// <param name="message">說明原因的驗證訊息。</param>
    /// <param name="memberName">附於驗證結果的欄位名稱。</param>
    /// <returns>可由呼叫端擲出的驗證例外。</returns>
    public static AbpValidationException Invalid(string message, string memberName)
    {
        return new AbpValidationException(message, [new ValidationResult(message, [memberName])]);
    }
}
