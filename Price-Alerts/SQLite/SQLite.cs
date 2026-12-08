using System.Data;
using System.Linq.Expressions;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using PriceAlerts.Models;

//TODO handle none unique quote entries in the writing method

//Anything that directly interacts with the SQLite Database
namespace SQLite
{
    public class Helper
    {
        private static string dbPath = Path.Combine(AppContext.BaseDirectory, "PriceAlerts.sqlite");


        public static SqliteConnection Connect()
        {
            SqliteConnection connection = new SqliteConnection($"Data Source={dbPath}");

            //Starts the connection so you can actually do stuff with the database
            connection.Open();

            return connection;
        }
        public void Initialize()
        {
            using SqliteConnection connection = Connect();
        }
        public void SetupDatabase()
        {
            using SqliteConnection connection = Connect();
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
                    "outstanding_shares"	NUMERIC,
                    "market_cap"	NUMERIC,
                    PRIMARY KEY("id" AUTOINCREMENT)
                );
            """;

            //execute the command, nothing needs to be returned.
            command.ExecuteNonQuery();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS "historicData" (
                    "id"	INTEGER,
                    "ticker"	TEXT NOT NULL,
                    "price"	NUMERIC NOT NULL,
                    "time"	NUMERIC NOT NULL,
                    PRIMARY KEY("id" AUTOINCREMENT)
                );
            """;

            //execute the command, nothing needs to be returned.
            command.ExecuteNonQuery();
        }
    }

    public class Read
    {
        public Dictionary<string, object> CompanyProfile(string symbol)
        {
            using SqliteConnection connection = Helper.Connect();
            using var command = connection.CreateCommand();

            Dictionary<string, object> result = new Dictionary<string, object>{};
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
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    result.Add(reader.GetName(i), reader.GetString(i));
                }
            }
            return result;
        }

        public Dictionary<int, decimal> HistoricData(string symbol)
        {
            using SqliteConnection connection = Helper.Connect();
            using var command = connection.CreateCommand();

            Dictionary<int, decimal> result = new Dictionary<int, decimal>{};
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

            while (reader.Read())
            {
                //keys must be unique
                if (!result.ContainsKey(reader.GetInt32(0)))
                {
                    result.Add(reader.GetInt32(0), reader.GetDecimal(1));
                }
            }
            return result;
        }


    }

    public class Write
    {
        public void HistoricData(Quote data)
        {
            using SqliteConnection connection = Helper.Connect();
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

        public void CompanyProfile(Dictionary<string, object> data)
        {
            using SqliteConnection connection = Helper.Connect();
            using var command = connection.CreateCommand();
            
            string symbol = (string)data["ticker"];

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
            command.Parameters.AddWithValue("$common_name", data["common_name"]);
            command.Parameters.AddWithValue("$country",data["country"]);
            command.Parameters.AddWithValue("$currency",data["currency"]);
            command.Parameters.AddWithValue("$ipo",data["ipo"]);
            command.Parameters.AddWithValue("$cached_logo_url",data["cached_logo_url"]);
            command.Parameters.AddWithValue("$industry",data["industry"]);
            command.Parameters.AddWithValue("$phone",data["phone"]);
            command.Parameters.AddWithValue("$website",data["website"]);
            command.Parameters.AddWithValue("$outstanding_shares",data["outstanding_shares"]);
            command.Parameters.AddWithValue("$market_cap",data["market_cap"]);

            //TODO currently crashes if a field is missing, should skip missing fields, DON'T OVERWRITE EXISTING DATA IF NULL
            command.ExecuteNonQuery();
        }
    }
}