using Microsoft.Data.Sqlite;
using PriceAlerts.Models;

//TODO handle none unique quote entries in the writing method

//Anything that directly interacts with the SQLite Database
namespace SQLite
{
    public class Helper
    {
        private static string dbPath = Path.Combine(AppContext.BaseDirectory, "PriceAlerts.sqlite");


        public static SqliteConnection Connect(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                path = dbPath;
            }

            //creates required directorys for the sqlite file
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            SqliteConnection connection = new SqliteConnection($"Data Source={path}");

            //Starts the connection so you can actually do stuff with the database
            connection.Open();

            return connection;
        }

        //Most useless method ever?
        public void Initialize(string? path = null)
        {
            using SqliteConnection connection = Connect(path);
        }

        public void SetupDatabase(string? path = null)
        {
            using SqliteConnection connection = Connect(path);
            using var command = connection.CreateCommand();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS "companyStatistics" (
                    "id"	INTEGER,
                    "ticker"	TEXT NOT NULL UNIQUE,
                    "common_name"	TEXT,
                    "country"	TEXT,
                    "currency"	TEXT,
                    "ipo"	TEXT,
                    "cached_logo_url"	TEXT,
                    "industry"	TEXT,
                    "phone"	TEXT,
                    "website"	TEXT,
                    "outstanding_shares"	TEXT,
                    "market_cap"	TEXT,
                    PRIMARY KEY("id" AUTOINCREMENT)
                );
            """;

            //execute the command, nothing needs to be returned.
            command.ExecuteNonQuery();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS "historicData" (
                    "id"	INTEGER,
                    "ticker"	TEXT NOT NULL,
                    "price"	TEXT NOT NULL,
                    "time"	INTEGER NOT NULL,
                    PRIMARY KEY("id" AUTOINCREMENT)
                );
            """;

            //execute the command, nothing needs to be returned.
            command.ExecuteNonQuery();
        }
    }

    public class Read
    {
        public CompanyProfile ReadCompanyProfile(string symbol, string? path = null)
        {
            using SqliteConnection connection = Helper.Connect(path);
            using var command = connection.CreateCommand();

            //All symbols in the database are stored in all caps
            symbol = symbol.ToUpper();

            command.CommandText = """
                SELECT common_name,
                country,
                currency,
                ipo,
                cached_logo_url,
                industry,
                phone,
                website,
                outstanding_shares,
                market_cap

                FROM companyStatistics
                WHERE ticker = $symbol
            """;

            //protection against injections attacks
            command.Parameters.AddWithValue("$symbol", symbol);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var result = new CompanyProfile( symbol,
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetDecimal(8),
                reader.GetDecimal(9));
                return result;
            }

            return new CompanyProfile();
        }

        public List<Quote> ReadHistoricData(string symbol, string? path = null)
        {
            using SqliteConnection connection = Helper.Connect(path);
            using var command = connection.CreateCommand();


            //All symbols in the database are stored in all caps
            symbol = symbol.ToUpper();

            command.CommandText = """
                SELECT time, price
                FROM historicData
                WHERE ticker = $symbol
            """;

            //protection against injections attacks
            command.Parameters.AddWithValue("$symbol", symbol);

            using var reader = command.ExecuteReader();
            List<Quote> result = [];
            while (reader.Read())
            {
                result.Add(new Quote(symbol, reader.GetDecimal(1),reader.GetInt32(0)));
            }
            return result;
        }


    }

    public class Write
    {
        public void WriteHistoricData(Quote data, string? path = null)
        {
            using SqliteConnection connection = Helper.Connect(path);
            using var command = connection.CreateCommand();
            
            string symbol = data.Ticker;

            //All symbols in the database are stored in all caps
            symbol = symbol.ToUpper();

            command.CommandText = """
                INSERT INTO historicData (
                ticker,
                price,
                time)

                VALUES (
                $ticker,
                $price,
                $time)
            """;

            //protection against injections attacks
            command.Parameters.AddWithValue("$ticker", symbol);
            command.Parameters.AddWithValue("$price", data.Price);
            command.Parameters.AddWithValue("$time", data.Time);

            //TODO currently crashes if a field is missing, should throw error but still refues to add data as all feilds are required.
            command.ExecuteNonQuery();
        }

        public void MultiWriteHistoricData(List<Quote> data, string? path = null)
        {
            using SqliteConnection connection = Helper.Connect(path);

            //transaction allows you to run many commands then write them all at once at the end
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            
            command.Transaction = transaction;

            command.CommandText = """
                INSERT INTO historicData (
                ticker,
                price,
                time)

                VALUES (
                $ticker,
                $price,
                $time)
            """;


            //protection against injections attacks
            //define the variables once then reuse inside loop
            var tickerParam = command.Parameters.Add("$ticker", SqliteType.Text);
            var priceParam = command.Parameters.Add("$price", SqliteType.Text);
            var timeParam = command.Parameters.Add("$time", SqliteType.Integer);


            for (int i = 0; i < data.Count; i++)
            {
                string symbol = data[i].Ticker;

                //All symbols in the database are stored in all caps
                symbol = symbol.ToUpper();

                tickerParam.Value = symbol;
                priceParam.Value = data[i].Price;
                timeParam.Value = data[i].Time;

                //TODO currently crashes if a field is missing, should throw error but still refues to add data as all feilds are required.
                command.ExecuteNonQuery();
            }


            //All the command writing at once
            transaction.Commit();
        }

        public void WriteCompanyProfile(CompanyProfile data, string? path = null)
        {
            using SqliteConnection connection = Helper.Connect(path);
            using var command = connection.CreateCommand();
            
            string symbol = data.Ticker;

            //All symbols in the database are stored in all caps
            symbol = symbol.ToUpper();

            command.CommandText = """
                INSERT OR REPLACE INTO companyStatistics (
                ticker,
                common_name,
                country,
                currency,
                ipo,
                cached_logo_url,
                industry,
                phone,
                website,
                outstanding_shares,
                market_cap)

                VALUES (
                $ticker,
                $common_name,
                $country,
                $currency,
                $ipo,
                $cached_logo_url,
                $industry,
                $phone,
                $website,
                $outstanding_shares,
                $market_cap)
            """;

            //protection against injections attacks
            command.Parameters.AddWithValue("$ticker", symbol);
            command.Parameters.AddWithValue("$common_name", data.CommonName);
            command.Parameters.AddWithValue("$country",data.Country);
            command.Parameters.AddWithValue("$currency",data.Currency);
            command.Parameters.AddWithValue("$ipo",data.Ipo);
            command.Parameters.AddWithValue("$cached_logo_url",data.CachedLogoUrl);
            command.Parameters.AddWithValue("$industry",data.Industry);
            command.Parameters.AddWithValue("$phone",data.Phone);
            command.Parameters.AddWithValue("$website",data.Website);
            command.Parameters.AddWithValue("$outstanding_shares",data.OutstandingShares);
            command.Parameters.AddWithValue("$market_cap",data.MarketCap);

            //TODO currently crashes if a field is missing, should skip missing fields, DON'T OVERWRITE EXISTING DATA IF NULL
            command.ExecuteNonQuery();
        }
    }
}