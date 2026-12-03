

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)
//Don't allow FINNHUB_API_KEY to be null, always replace with string.Empty instead

namespace PriceAlerts
{
    class Program
    {
        static void Main(string[] args)
        {
        string FINNHUB_API_KEY = FinnhubAPI.keyManagement.Initialize();

        }
    }
}
















