using Xunit;

public sealed class PhoneOwnershipPolicyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("new-owner")]
    [InlineData("NEW-OWNER")]
    public void NonReplacementKeepsNormalReviewTitle(string? currentOwner)
    {
        Assert.False(PhoneOwnershipPolicy.IsReplacement(currentOwner, "new-owner"));
        Assert.Equal(
            "Review phone provisioning",
            PhoneOwnershipPolicy.ReviewTitle(
                "Review phone provisioning",
                currentOwner,
                "new-owner"));
    }

    [Fact]
    public void ReplacementRequiresExplicitConfirmationTitle()
    {
        Assert.True(PhoneOwnershipPolicy.IsReplacement("old-owner", "new-owner"));
        Assert.Equal(
            "Confirm ownership replacement: 'old-owner' to 'new-owner'",
            PhoneOwnershipPolicy.ReviewTitle(
                "Review phone provisioning",
                "old-owner",
                "new-owner"));
        Assert.Equal(
            "Replace 'old-owner'",
            PhoneOwnershipPolicy.ActionLabel("old-owner", "new-owner"));
    }
}
