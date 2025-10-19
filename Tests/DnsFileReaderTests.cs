using Server;

namespace Tests;

public class DnsFileReaderTests
{
    private const string DataFileRelativePath = "../../../../dns_records.csv";

    [Fact]
    public void DnsFileReader_NotValidFile_FileNotFound()
    {
        Assert.Throws<FileNotFoundException>(() => new DnsFileReader("abc.txt"));
    }
    
    [Fact]
    public void ExtractDataFromFile_UnknowDomainName_ShouldReturnIpv4()
    {
        var dnsFileReader = new DnsFileReader(DataFileRelativePath);
        Assert.Throws<UnknowDomainNameException>(() => dnsFileReader.ExtractDataFromFile("abc.com", QueryType.A));
    }
    
    [Fact]
    public void ExtractDataFromFile_GetQueryTypeAField_ShouldReturnIpv4()
    {
        var dnsFileReader = new DnsFileReader(DataFileRelativePath);
        var actual = dnsFileReader.ExtractDataFromFile("google.com", QueryType.A);
        
        Assert.Equal("8.8.8.8", actual);
    }
    
    [Fact]
    public void ExtractDataFromFile_GetQueryTypeAAAAField_ShouldReturnIpv6()
    {
        var dnsFileReader = new DnsFileReader(DataFileRelativePath);
        var actual = dnsFileReader.ExtractDataFromFile("ibm.com", QueryType.Aaaa);
        
        Assert.Equal("1234::", actual);
    }
    
    [Fact]
    public void ExtractDataFromFile_GetQueryTypeMxField_ShouldReturnEmail()
    {
        var dnsFileReader = new DnsFileReader(DataFileRelativePath);
        var actual = dnsFileReader.ExtractDataFromFile("cloudflare.com", QueryType.Mx);
        
        Assert.Equal("mail@cloudflare.com", actual);
    }
}
