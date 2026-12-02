using System.Net;
using DotNetEnv;
using System.Text.Json;
using System;

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)
//Don't allow FINNHUB_API_KEY to be null, always replace with string.Empty instead


bool ValidFinnhubKey = false;
//Setup for http requests
HttpClient client = new HttpClient();

//Find the path for the .env
var envPath = Path.Combine(AppContext.BaseDirectory, ".env");
//Loads .env only if it exists
if (File.Exists(envPath))
{
    Env.Load(envPath);
} else
{
    //Creates .env if it doesn't exist
    File.WriteAllText(envPath, String.Empty);
    Console.WriteLine("No .env file existed, automatically created one.");
    //Although it is loading a empty file it helps with error handling later on.
    Env.Load(envPath);
}


//Load local Finnhub API key
//stings? allows varible to be null if necessary
string? FINNHUB_API_KEY = Environment.GetEnvironmentVariable("FINNHUB_API_KEY");

//Check if local Finnhub API key exists
if (String.IsNullOrWhiteSpace(FINNHUB_API_KEY))
{
    Console.WriteLine("No API key for Finnhub was found.");
    FinnhubKeyInstallHelp();
} else
{
    Console.WriteLine("Finnhub API key exists.");

    //Check if the Finnhub API key is valid
    if (ValidateFinnhubKey() == false)
    {
        Console.WriteLine("Finnhub authentication failed.");
        FinnhubKeyInstallHelp();
    } else
    {
        Console.WriteLine("Finnhub authentication passed.");
        ValidFinnhubKey = true;
    }
}



decimal GetStockPrice(string symbol)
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
            FatalError($"An unusual error was recived while pinging Finnhub. Request error: {e.Message}");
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
        FatalError($"Failed to pharse data from Finnhub API. Check that you are running the lastest version.");
    }
    
    //Check that price isn't 0
    if (price == 0)
    {
        //TODO add more error handling than just say there is an error.
        Error($"The price of {symbol} returned as 0, either {symbol} is not a valid stock or there is an error with the Finnhub API.");
    }

    return price;
}

bool ValidateFinnhubKey()
{
    //Remove whitespaces from start and end
    FINNHUB_API_KEY = FINNHUB_API_KEY?.Trim();
    //Check Apple stock to verify API key authenticity
    //Error if zero or less
    if (GetStockPrice("AAPL") <= 0)
    {
        //Error code
        return (false);
    }
    else
    {
        //Pass code
        return (true);
    }
}



void FinnhubKeyInstallHelp()
{
    Console.WriteLine("To get your free Finnhub API key:");
    Console.WriteLine("1. Navigate to https://finnhub.io/register");
    Console.WriteLine("2. Enter a Name, Email and Password");
    Console.WriteLine("3. Press sign up");
    Console.WriteLine("4. Copy your API key");
    Console.WriteLine("5. Paste the API key below");

    //POTENTIALLY UNSAFE, API KEY MAY BE INCLUDED IN LOGS
    FINNHUB_API_KEY = Console.ReadLine();
    //if empty prompt user on how to exit the program and give them a chance to retry

    while (ValidFinnhubKey == false)
    {
        if (string.IsNullOrWhiteSpace(FINNHUB_API_KEY))
        {
            Console.WriteLine("No API key was entered. Press CTRL + C to exit or enter your API key below.");
            FINNHUB_API_KEY = Console.ReadLine();
        }
        else
        {
            if (ValidateFinnhubKey() == false)
            {
                Console.WriteLine("Invalid API key was entered. Press CTRL + C to exit or enter your API key below.");
                FINNHUB_API_KEY = Console.ReadLine();
            }
            else
            {
                Console.WriteLine("API key succesfully validated.");
                ValidFinnhubKey = true;
            }
        }
    }

    //Save key to .env
    SaveToEnv("FINNHUB_API_KEY",FINNHUB_API_KEY);
}


void FatalError(string description)
{
    Console.WriteLine($"Fatal Error: {description}");
    Console.WriteLine("If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
    Environment.Exit(1);
}

void Error(string description)
{
    Console.WriteLine($"Error: {description}");
    Console.WriteLine("If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
}

void SaveToEnv(string identifier, string data)
{
    var ENV_LINES = new List<string>();

    //Check if .env exists before attempting to load
    if (File.Exists(envPath))
    {
        //Load all lines from .env
        var existingLines = File.ReadAllLines(envPath);

        foreach (var line in existingLines)
        {
            //Trimming
            var trimmedLine = line.TrimStart();
            var isTargetKey = trimmedLine.StartsWith($"{identifier}=", StringComparison.Ordinal);

            //Adds every line back except the requested line
            if (!isTargetKey)
            {
                ENV_LINES.Add(line);
            }
        }
    }

    //Adds the requested line
    ENV_LINES.Add($"{identifier}={data}");

    //Writes to the file
    File.WriteAllLines(envPath, ENV_LINES);
}