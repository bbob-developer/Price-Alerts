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

        //test saving company data
        Utils.API.SaveCompanyData("aapl", FINNHUB_API_KEY);
        //test saving, also uses quote
        Utils.API.SaveCurrentQuote("aapl", FINNHUB_API_KEY);
        //test searching for stock
        apiCalls.SearchStocks("apple", FINNHUB_API_KEY);
        //test for a quote with incorrect symbol
        apiCalls.GetQuote("appl", FINNHUB_API_KEY);


        //TODO update methods to work with new api helper
        var companyProfile = dbRead.CompanyProfile("aapl");
        var historicData = dbRead.HistoricData("aapl");
        }
    }
}
















