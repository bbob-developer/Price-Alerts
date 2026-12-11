namespace PriceAlerts.Tests;
using DotNetEnv;
using System.Diagnostics;
using PriceAlerts;
using PriceAlerts.Models;
using System.Collections.ObjectModel;
using System.Reflection.Metadata.Ecma335;

public static class TestConfig
{
    public static string? GetFinnhubKey()
    {
        string? apiKey = Environment.GetEnvironmentVariable("FINNHUB_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            return apiKey;
        }
        else
        {
            //.env is copied to build folder
            var envPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, ".env"));
            if (File.Exists(envPath))
            {
                Env.Load(envPath);
                apiKey = Environment.GetEnvironmentVariable("FINNHUB_API_KEY");
                return apiKey;
            } 
        }
        return "";
    }

}


public class UnitTest1
{
    [Fact]
    public void FinnhubKeyLocallyAvalible()
    {
        var apiKey = TestConfig.GetFinnhubKey();

        Assert.False(
            string.IsNullOrWhiteSpace(apiKey),
            "Set FINNHUB_API_KEY in the enviroment or in local .env before running tests."
        );
    }

    [Theory]
    [InlineData("AAPL",false)]
    [InlineData("aapl",false)]
    [InlineData("aApL",false)]
    [InlineData("  AAPL ",false)]
    [InlineData("APPLE",true)]
    [InlineData("",true)]
    [InlineData("foo#bar&baz=1",true)]
    [InlineData("100%25",true)]
    [InlineData("a+b c",true)]
    [InlineData("café 🚀",true)]
    [InlineData("file.txt%00.jpg",true)]
    public void ValidQuoteTest(string symbol, bool expectError)
    {
        Console.WriteLine($"current symbol: {symbol}");
        string? FINNHUB_API_KEY = TestConfig.GetFinnhubKey();

        //Instant fail if the api key is null or missing
        Assert.False(
            string.IsNullOrWhiteSpace(FINNHUB_API_KEY),
            "Set FINNHUB_API_KEY in the enviroment or in local .env before running tests."
        );

        var quote = FinnhubAPI.apiCalls.GetQuote(symbol, FINNHUB_API_KEY);

        if (expectError)
        {
            //Check for symbol
            Assert.Equal("ERROR", quote.Ticker);

            Assert.Equal(-1, quote.Price);
            Assert.Equal(-1, quote.Time);
        }
        else
        {
            //Check for symbol
            Assert.Equal("AAPL", quote.Ticker);

            Assert.True(quote.Price > 0, $"Expected Price > 0, but got {quote.Price}.");
            Assert.True(quote.Time > 0, $"Expected Time > 0, but got {quote.Time}.");
        }
    }

    [Fact]
    public void ProfileReadTest()
    {
        var Expected = new CompanyProfile("AAPL","Apple Inc.","US","USD","1980-12-12","https://static2.finnhub.io/file/publicdatany/finnhubimage/stock_logo/AAPL.png",
        "Technology","14089961010","https://www.apple.com/",14594.18m,5026245.7524895798m);

        var dbRead = new SQLite.Read();
        string TestPath = Path.Combine(AppContext.BaseDirectory, "TESTINGDATA.sqlite");
        var response = dbRead.ReadCompanyProfile("AAPL",TestPath);

        Assert.Equal(Expected,response);
    }

    [Fact]
    public void QuoteReadTest()
    {
        List<Quote> expected = [];
        expected = [
            new ("AAPL", 1, 1704067200),
            new ("AAPL", 24, 1704068580),
            new ("AAPL", 2, 1704067260),
            new ("AAPL", 3, 1704067320),
            new ("AAPL", 4, 1704067380)
        ];

        var dbRead = new SQLite.Read();
        string TestPath = Path.Combine(AppContext.BaseDirectory, "TESTINGDATA.sqlite");
        var response = dbRead.ReadHistoricData("AAPL",TestPath);

        Assert.Equal(response,expected);
    }
}
