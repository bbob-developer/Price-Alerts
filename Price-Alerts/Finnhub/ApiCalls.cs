using System.Net;
using System.Text.Json;
using Microsoft.VisualBasic;
using SQLitePCL;

//Anything that directly interacts with the FinnHub API
//Also currently includes some helper methods(GetStockPrice), plan on moving them away so it's just raw, but might intergrate json deserialize in raw

//TODO add better error handling for HttpRequestException
//TODO RawQuote and RawCompanyProfile are nearly identical, clean up? New method RawApiFetch????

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
            rawResponse = RawQuote(symbol,FINNHUB_API_KEY);
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                Utils.Helper.Error($"No response was recived when quoting {symbol}.");
                //-2 for this error i guess
                return -2;
            } else if (rawResponse == "-1")
            {
                Utils.Helper.Error("Finnhub authentication failed. Try resetting your API key.");
                //pass it on
                return -1;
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

        public static string RawQuote(string symbol, string FINNHUB_API_KEY)
        {
            string response = "";
            try
            {
                //Remove potential whitespace from symbol
                symbol = symbol.Trim();
                //Uri.EscapeDataString replaces symbols with correct URL formating. eg ? becomes %3F
                var URL = $"https://finnhub.io/api/v1/quote?symbol={Uri.EscapeDataString(symbol)}&token={Uri.EscapeDataString(FINNHUB_API_KEY)}";
                //Get the API data
                response = client.GetStringAsync(URL).GetAwaiter().GetResult();
                //GetAwaiter().GetResults() blocks the http calling thread, worth researching if doing many calls becomes an issue in the future.
            }
            //If error code is returned
            catch (HttpRequestException e)
            {
                //Failed authentication errors
                if(e.StatusCode == HttpStatusCode.Unauthorized || e.StatusCode == HttpStatusCode.Forbidden)
                {
                    //using -1 as error code
                    return "-1";
                }
                else
                {
                    Utils.Helper.FatalError($"An unusual error was recived while pinging Finnhub. Request error: {e.Message}");
                }
            } catch (Exception)
            {
                //TODO add error handling for other errors
            }
            return response;
        }

        public static string RawCompanyProfile(string symbol, string FINNHUB_API_KEY)
        {
            string response = "";
            try
            {
                //Remove potential whitespace from symbol
                symbol = symbol.Trim();
                //Uri.EscapeDataString replaces symbols with correct URL formating. eg ? becomes %3F
                var URL = $"https://finnhub.io/api/v1/stock/profile2?symbol={Uri.EscapeDataString(symbol)}&token={Uri.EscapeDataString(FINNHUB_API_KEY)}";
                //Get the API data
                response = client.GetStringAsync(URL).GetAwaiter().GetResult();
                //GetAwaiter().GetResults() blocks the http calling thread, worth researching if doing many calls becomes an issue in the future.
            }
            //If error code is returned
            catch (HttpRequestException e)
            {
                //Failed authentication errors
                if(e.StatusCode == HttpStatusCode.Unauthorized || e.StatusCode == HttpStatusCode.Forbidden)
                {
                    //using -1 as error code
                    return "-1";
                }
                else
                {
                    Utils.Helper.FatalError($"An unusual error was recived while pinging Finnhub. Request error: {e.Message}");
                }
            } catch (Exception)
            {
                //TODO add error handling for other errors
            }
            return response;
        }
    }
}