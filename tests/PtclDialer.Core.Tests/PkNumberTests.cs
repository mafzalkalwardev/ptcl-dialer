using PtclDialer.Core.Dialing;

namespace PtclDialer.Core.Tests;

public class PkNumberTests
{
    [Theory]
    [InlineData("+923001234567", "+923001234567", "03001234567")]
    [InlineData("+92 300-1234567", "+923001234567", "03001234567")]
    [InlineData("0300 1234567", "+923001234567", "03001234567")]
    [InlineData("02134567890", "+922134567890", "02134567890")]
    public void Pakistani_numbers_dial_with_a_trunk_zero(string input, string stored, string dial)
    {
        var plan = PkNumber.Normalize(input);

        Assert.True(plan.Ok);
        Assert.False(plan.NeedsInternationalConfirm);
        Assert.Equal(stored, plan.Stored);
        Assert.Equal(dial, plan.DialString);
    }

    [Theory]
    [InlineData("15")]
    [InlineData("16")]
    [InlineData("115")]
    [InlineData("1122")]
    [InlineData("130")]
    public void Short_codes_stay_short(string code)
    {
        var plan = PkNumber.Normalize(code);

        Assert.True(plan.Ok);
        Assert.False(plan.NeedsInternationalConfirm);
        Assert.Equal(code, plan.Stored);
        Assert.Equal(code, plan.DialString);
    }

    [Fact]
    public void International_prefix_asks_for_confirmation()
    {
        var plan = PkNumber.Normalize("00441234567890");

        Assert.True(plan.Ok);
        Assert.True(plan.NeedsInternationalConfirm);
        Assert.Equal("00441234567890", plan.DialString);
    }

    [Fact]
    public void Plus_prefix_outside_pakistan_becomes_international_dialing()
    {
        var plan = PkNumber.Normalize("+14155552671");

        Assert.True(plan.Ok);
        Assert.True(plan.NeedsInternationalConfirm);
        Assert.Equal("0014155552671", plan.DialString);
    }

    [Fact]
    public void Star_codes_dial_as_typed()
    {
        var plan = PkNumber.Normalize("*21#");

        Assert.True(plan.Ok);
        Assert.Equal("*21#", plan.DialString);
        Assert.False(plan.NeedsInternationalConfirm);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("+9203001234567")]
    [InlineData("3001234567")]
    public void Invalid_numbers_are_rejected(string input)
    {
        var plan = PkNumber.Normalize(input);

        Assert.False(plan.Ok);
        Assert.False(string.IsNullOrWhiteSpace(plan.Error));
    }
}
