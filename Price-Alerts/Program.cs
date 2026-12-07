using System.Collections.ObjectModel;
using System.Text.Json;
using FinnhubAPI;
using SQLitePCL;

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)
//Don't allow FINNHUB_API_KEY to be null, always replace with string.Empty instead

namespace PriceAlerts
{
    class Program
    {
        static void Main(string[] args)
        {
        var dbHelper = new SQLite.Helper();
        var dbWrite = new SQLite.Write();
        var dbRead = new SQLite.Read();
        string FINNHUB_API_KEY = FinnhubAPI.keyManagement.Initialize();
        dbHelper.Initialize();
        dbHelper.SetupDatabase();

        Utils.API.SaveCompanyData("aapl", FINNHUB_API_KEY);
        Console.WriteLine(Utils.API.SaveCurrentQuote("aapl", FINNHUB_API_KEY));
        apiCalls.SearchStocks("apple", FINNHUB_API_KEY);

        var companyProfile = dbRead.CompanyProfile("aapl");
        var historicData = dbRead.HistoricData("aapl");
        }
    }
}
















