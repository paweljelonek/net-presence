using System;
using NetPresence.Services;
using Xunit;

namespace NetPresence.Tests;

public class LicenseTextsTests
{
    [Fact]
    public void Names_StartWithAppLicenseAndThirdPartyNotices()
    {
        Assert.Equal("LICENSE", LicenseTexts.Names[0]);
        Assert.Equal("THIRD-PARTY-NOTICES.txt", LicenseTexts.Names[1]);
    }

    [Fact]
    public void Read_AllTexts_AreNotEmpty()
        => Assert.All(LicenseTexts.Names, name => Assert.False(string.IsNullOrWhiteSpace(LicenseTexts.Read(name))));

    [Theory]
    [InlineData("LICENSE", "MIT License")]
    [InlineData("LGPL-3.0.txt", "GNU LESSER GENERAL PUBLIC LICENSE")]
    [InlineData("GPL-3.0.txt", "GNU GENERAL PUBLIC LICENSE")]
    [InlineData("NOTICES-dotnet.txt", ".NET")]
    [InlineData("NOTICES-SkiaSharp-HarfBuzzSharp.txt", "HarfBuzz")]
    [InlineData("NOTICES-Avalonia.txt", "WPF")]
    public void Read_ReturnsExpectedText(string name, string expected)
        => Assert.Contains(expected, LicenseTexts.Read(name));

    [Theory]
    [InlineData(".NET runtime")]
    [InlineData("Avalonia")]
    [InlineData("CommunityToolkit.Mvvm")]
    [InlineData("Inter font")]
    [InlineData("libuiohook")]
    [InlineData("MicroCom.Runtime")]
    [InlineData("SharpHook")]
    [InlineData("SkiaSharp")]
    [InlineData("Tmds.DBus.Protocol")]
    public void ThirdPartyNotices_MentionEveryShippedComponent(string component)
        => Assert.Contains(component, LicenseTexts.Read("THIRD-PARTY-NOTICES.txt"));

    [Fact]
    public void Read_UnknownName_Throws()
        => Assert.Throws<ArgumentException>(() => LicenseTexts.Read("nope.txt"));
}
