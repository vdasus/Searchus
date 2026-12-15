namespace Searchus.Windows.Tests;

internal static class TestData
{
    /// <summary>For query "abc": exact "abc" first (shorter), then "abc_x", then the gapped "xaxbxc"; "zzz" does not match.</summary>
    public static readonly string[] Strings = ["xaxbxc", "zzz", "abc_x", "abc"];

    public static readonly string[] AbcOrder = ["abc", "abc_x", "xaxbxc"];

    public static readonly Row[] Rows =
    [
        new("alpha", @"c:\data\other"),
        new("report", @"d:\temp\dir-obs\"),
        new("drobs", @"c:\x"),
        new("beta", @"c:\y"),
    ];
}

public sealed record Row(string Name, string Path)
{
    public override string ToString() => Name;
}
