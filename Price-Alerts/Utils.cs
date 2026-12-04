

//Anything that doesn't fit anywhere neatly
namespace Utils
{
    public static class Helper {

        public static void SaveToEnv(string identifier, string data)
        {
            //Find the path for the .env
            var envPath = Path.Combine(AppContext.BaseDirectory, ".env");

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




        public static void FatalError(string description)
        {
            Console.WriteLine($"Fatal Error: {description}");
            Console.WriteLine("If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
            Environment.Exit(1);
        }

        public static void Error(string description)
        {
            Console.WriteLine($"Error: {description}");
            Console.WriteLine("If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
        }
    }
}