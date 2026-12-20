using System.Text;
using Dms.Core.Services;

namespace Dms.UnitTests;

public class FileHasherTests
{
    [Fact]
    public void ComputeSha256_KnownInput_ReturnsPublishedHash()
    {
        var hash = FileHasher.ComputeSha256(Encoding.ASCII.GetBytes("abc"));

        // Official SHA-256 test vector from FIPS 180
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", hash);
    }

    [Fact]
    public void ComputeSha256_OneDifferentByte_ReturnsDifferentHash()
    {
        Assert.NotEqual(FileHasher.ComputeSha256([1, 2, 3]), FileHasher.ComputeSha256([1, 2, 4]));
    }
}
