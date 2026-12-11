using FinnhubAPI;

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)
//Don't allow FINNHUB_API_KEY to be null, always replace with "" instead


//SQLite doesn't surport decimal, all my fancy decimal numbers have been getting converted to floats. (-_-)  I guess I will store them as text then.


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


        var companyProfile = dbRead.ReadCompanyProfile("aapl");
        var historicData = dbRead.ReadHistoricData("aapl");
        }
    }
}
















