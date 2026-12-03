using System.Net;
using System.Text.Json;


namespace FinnhubAPI
{
    public static class apiCalls 
    {
        //Setup for http requests
        //static to fit everything else, and it never needs to change so readonly.
        static readonly HttpClient client = new HttpClient();

        public static decimal GetStockPrice(string symbol, string FINNHUB_API_KEY)
        {
            string rawResponse = "";

            try
            {
                //Remove potential whitespace from symbol
                symbol = symbol.Trim();
                //Uri.EscapeDataString replaces symbols with correct URL formating. eg ? becomes %3F
                var URL = $"https://finnhub.io/api/v1/quote?symbol={Uri.EscapeDataString(symbol)}&token={Uri.EscapeDataString(FINNHUB_API_KEY)}";
                //Get the API data
                rawResponse = client.GetStringAsync(URL).GetAwaiter().GetResult();
                //GetAwaiter().GetResults() bocks the http calling thread, worth researching if doing many calls becomes an issue in the future.
            }
            //If error code is returned
            catch (HttpRequestException e)
            {
                //Failed authentication errors
                if(e.StatusCode == HttpStatusCode.Unauthorized || e.StatusCode == HttpStatusCode.Forbidden)
                {
                    Console.WriteLine("Finnhub authentication failed. Try resetting your API key.");
                    //using -1 as error code
                    return -1;
                }
                else
                {
                    Utils.Helper.FatalError($"An unusual error was recived while pinging Finnhub. Request error: {e.Message}");
                }
            } catch (Exception)
            {
                //TODO add error handling for other errors
            }

            //Convert the raw JSON to a varible c# can understand
            var response = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawResponse);

            //Declare price as to not fail if converting it doesn't work
            //Decimal is better in this context over float
            decimal price = 0;
            
            try
            {
                price = response["c"].GetDecimal();
            } catch (Exception)
            {
                //TODO add better error handling, one peice of miss formated data could be a one off error.
                Utils.Helper.FatalError($"Failed to pharse data from Finnhub API. Check that you are running the lastest version.");
            }
            
            //Check that price isn't 0
            if (price == 0)
            {
                //TODO add more error handling than just say there is an error.
                Utils.Helper.Error($"The price of {symbol} returned as 0, either {symbol} is not a valid stock or there is an error with the Finnhub API.");
            }

            return price;
        }
    }
}