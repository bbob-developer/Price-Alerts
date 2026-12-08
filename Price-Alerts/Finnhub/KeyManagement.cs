using DotNetEnv;


//Anything that is purely interacting with the FinnHub key
namespace FinnhubAPI
{
    public static class keyManagement 
    {
        public static string Initialize () {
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
            string? apiKey = Environment.GetEnvironmentVariable("FINNHUB_API_KEY");

            //Check if local Finnhub API key exists
            if (String.IsNullOrWhiteSpace(apiKey))
            {
                Console.WriteLine("No API key for Finnhub was found.");
                apiKey = FinnhubKeyInstallHelp();
            } else
            {
                Console.WriteLine("Finnhub API key exists.");

                //Check if the Finnhub API key is valid
                if (!ValidateFinnhubKey(apiKey))
                {
                    Console.WriteLine("Finnhub authentication failed.");
                    apiKey = FinnhubKeyInstallHelp();
                } else
                {
                    Console.WriteLine("Finnhub authentication passed.");
                }
            }
            //Remove whitespaces from start and end
            apiKey = apiKey.Trim();
            return apiKey;
            
        }

        public static bool ValidateFinnhubKey(string apiKey)
        {
            //Remove whitespaces from start and end
            apiKey = apiKey.Trim();
            //Check Apple stock to verify API key authenticity
            //Error if zero or less
            //TODO 0 and -1 indicate different errors, use that
            if (FinnhubAPI.apiCalls.GetQuote("AAPL",apiKey).Price <= 0)
            {
                //Error code
                return false;
            }
            else
            {
                //Pass code
                return true;
            }
        }

        public static string FinnhubKeyInstallHelp()
        {
            Console.WriteLine("To get your free Finnhub API key:");
            Console.WriteLine("1. Navigate to https://finnhub.io/register");
            Console.WriteLine("2. Enter a Name, Email and Password");
            Console.WriteLine("3. Press sign up");
            Console.WriteLine("4. Copy your API key");
            Console.WriteLine("5. Paste the API key below");

            //POTENTIALLY UNSAFE, API KEY MAY BE INCLUDED IN LOGS
            string? apiKey = Console.ReadLine();
            //if empty prompt user on how to exit the program and give them a chance to retry

            while (true)
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    Console.WriteLine("No API key was entered. Press CTRL + C to exit or enter your API key below.");
                    apiKey = Console.ReadLine();
                }
                else
                {
                    if (!ValidateFinnhubKey(apiKey))
                    {
                        Console.WriteLine("Invalid API key was entered. Press CTRL + C to exit or enter your API key below.");
                        apiKey = Console.ReadLine();
                    }
                    else
                    {
                        Console.WriteLine("API key succesfully validated.");

                        //Remove whitespaces from start and end
                        apiKey = apiKey.Trim();

                        //Save key to .env
                        Utils.Helper.SaveToEnv("FINNHUB_API_KEY",apiKey);

                        return apiKey;
                    }
                }
            }
        }
    }
}