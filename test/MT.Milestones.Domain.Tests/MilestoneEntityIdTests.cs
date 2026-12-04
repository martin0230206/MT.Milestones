using System;
using System.Globalization;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace MT.Milestones;

/// <summary>驗證使用端可跨文化重算里程碑識別值。</summary>
public sealed class MilestoneEntityIdTests
{
    /// <summary>不變文化適用於單鍵，複合鍵則保留主鍵的順序與邊界。</summary>
    [Fact]
    public void FormatsScalarAndCompositeKeysIndependentlyOfCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var first = Guid.Parse("8b5a1b47-eabd-4550-8a98-a80ea7f1395c");
        var second = Guid.Parse("9d002155-18ae-4850-bfd5-9e8a5499c644");

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var numericId = MilestoneEntityId.Format(new KeyEntity([123.450m]));
            var compositeId = MilestoneEntityId.Format(new KeyEntity([first, second]));

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Assert.Equal("123.45", numericId);
            Assert.Equal(compositeId, MilestoneEntityId.Format(new KeyEntity([first, second])));
            Assert.NotEqual(compositeId, MilestoneEntityId.Format(new KeyEntity([second, first])));
            Assert.NotEqual(MilestoneEntityId.Format(new KeyEntity(["ab", "c"])),
                MilestoneEntityId.Format(new KeyEntity(["a", "bc"])));
            Assert.InRange(compositeId.Length, 1, MilestoneConsts.MaxEntityIdLength);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    /// <summary>提供刻意以不同型別或多項成分組成的測試主鍵。</summary>
    /// <param name="keys">測試指定的主鍵。</param>
    private sealed class KeyEntity(object?[] keys) : Entity
    {
        /// <inheritdoc />
        public override object?[] GetKeys() => keys;
    }
}
