namespace PriceAlerts.Tests;

using System.Net;
using PriceAlerts.Models;


public class SQLiteTests
{
    [Fact]
    public void DatabaseSetupTest()
    {
        var dbHelper = new SQLite.Helper();

        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "SetupTest.sqlite");


        dbHelper.SetupDatabase(TestPath);

        //Slight pause to ensure file is free to delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }

    [Fact]
    public void ProfileReadTest()
    {
        var Expected = new CompanyProfile("AAPL","Apple Inc.","US","USD","1980-12-12","https://static2.finnhub.io/file/publicdatany/finnhubimage/stock_logo/AAPL.png",
        "Technology","14089961010","https://www.apple.com/",14594.18m,5026245.75248958m);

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

    [Fact]
    public void ProfileWriteTest()
    {
        var dbWrite = new SQLite.Write();
        var dbHelper = new SQLite.Helper();

        var example = new CompanyProfile("AAPL","Apple Inc.","US","USD","1980-12-12","https://static2.finnhub.io/file/publicdatany/finnhubimage/stock_logo/AAPL.png","Technology","14089961010","https://www.apple.com/",14594.18m,5026245.75248958m);
        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "ProfileWrite.sqlite");

        dbHelper.SetupDatabase(TestPath);
        dbWrite.WriteCompanyProfile(example,TestPath);

        //Slight pause to ensure file is free before delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }


    [Fact]
    public void QuoteWriteTest()
    {
        var dbWrite = new SQLite.Write();
        var dbHelper = new SQLite.Helper();

        var example = new Quote("AAPL", 400, 1704067200);
        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "QuoteWrite.sqlite");

        dbHelper.SetupDatabase(TestPath);
        dbWrite.WriteHistoricData(example,TestPath);

        //Slight pause to ensure file is free before delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }
    
    [Fact]
    public void ProfileWriteReadTest()
    {
        var dbRead = new SQLite.Read();
        var dbWrite = new SQLite.Write();
        var dbHelper = new SQLite.Helper();

        var example = new CompanyProfile("AAPL","Apple Inc.","US","USD","1980-12-12","https://static2.finnhub.io/file/publicdatany/finnhubimage/stock_logo/AAPL.png","Technology","14089961010","https://www.apple.com/",14594.18m,5026245.75248958m);
        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "ProfileWriteRead.sqlite");

        dbHelper.SetupDatabase(TestPath);
        dbWrite.WriteCompanyProfile(example,TestPath);

        var response = dbRead.ReadCompanyProfile("AAPL",TestPath);

        Assert.Equal(example, response);

        //Slight pause to ensure file is free before delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }


    [Fact]
    public void QuoteWriteReadTest()
    {
        var dbRead = new SQLite.Read();
        var dbWrite = new SQLite.Write();
        var dbHelper = new SQLite.Helper();

        var example = new Quote("AAPL", 400, 1704067200);
        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "QuoteWriteRead.sqlite");

        dbHelper.SetupDatabase(TestPath);
        dbWrite.WriteHistoricData(example,TestPath);

        var response = dbRead.ReadHistoricData("AAPL",TestPath);

        Assert.Equal(example, response[0]);

        //Slight pause to ensure file is free before delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }

    [Fact]
    public void ProfileHelperTest()
    {
        var dbHelper = new SQLite.Helper();
        string? FINNHUB_API_KEY = TestConfig.GetFinnhubKey();

        //Instant fail if the api key is null or missing
        Assert.False(
            string.IsNullOrWhiteSpace(FINNHUB_API_KEY),
            "Set FINNHUB_API_KEY in the enviroment or in local .env before running tests."
        );

        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "ProfileHelper.sqlite");

        dbHelper.SetupDatabase(TestPath);
        Utils.API.SaveCompanyData("AAPL",FINNHUB_API_KEY,TestPath);

        //Slight pause to ensure file is free before delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }


    [Fact]
    public void QuoteHelperTest()
    {
        var dbHelper = new SQLite.Helper();
        string? FINNHUB_API_KEY = TestConfig.GetFinnhubKey();

        //Instant fail if the api key is null or missing
        Assert.False(
            string.IsNullOrWhiteSpace(FINNHUB_API_KEY),
            "Set FINNHUB_API_KEY in the enviroment or in local .env before running tests."
        );

        string TestPath = Path.Combine(AppContext.BaseDirectory, "TestingTemp", "QuoteHelper.sqlite");

        dbHelper.SetupDatabase(TestPath);
        var response = Utils.API.SaveCurrentQuote("AAPL",FINNHUB_API_KEY,TestPath);

        Assert.True(response.Price > 0,$"Expected Price > 0, but got {response.Price}.");
        //Slight pause to ensure file is free before delete
        Thread.Sleep(10);
        File.Delete(TestPath);
    }
}