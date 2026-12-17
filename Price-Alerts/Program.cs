using FinnhubAPI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PriceAlerts.Models;
using Utils;

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)
//Don't allow FinnhubApiKey to be null, always replace with "" instead


//SQLite doesn't surport decimal, all my fancy decimal numbers have been getting converted to floats. (-_-)  I guess I will store them as text then.


namespace PriceAlerts
{
    class Program
    {
        static async Task Main(string[] args)
        {
        var dbHelper = new SQLite.Helper();
        var dbWrite = new SQLite.Write();
        var dbRead = new SQLite.Read();
        string FinnhubApiKey = FinnhubAPI.keyManagement.Initialize();
        dbHelper.Initialize();
        dbHelper.SetupDatabase();

        //test saving company data
        Utils.API.SaveCompanyData("aapl", FinnhubApiKey);
        //test saving, also uses quote
        Utils.API.SaveCurrentQuote("aapl", FinnhubApiKey);
        //test searching for stock
        ApiCalls.SearchStocks("apple", FinnhubApiKey);
        //test for a quote with incorrect symbol
        ApiCalls.GetQuote("appl", FinnhubApiKey);


        var companyProfile = dbRead.ReadCompanyProfile("aapl");
        var historicData = dbRead.ReadHistoricData("aapl");

        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

        var config = ConfigManagment.LoadConfig();



        builder.Services.AddHostedService(sp =>
                new DataPollingWorker(FinnhubApiKey));

        using var host = builder.Build();
        await host.RunAsync();

        }
    }
}
















