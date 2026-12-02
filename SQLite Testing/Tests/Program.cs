using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;

//TODO fix having to copy hello.db to build folder

var dbPath = Path.Combine(AppContext.BaseDirectory, "hello.db");
//main variable and specifies the location of the database.
//Also creates database if it doesn't exist
using var connection = new SqliteConnection($"Data Source={dbPath}");

//Starts the connection so you can actually do stuff with the database
connection.Open();

//using prefix means it will clean it up automatically
//Another variable to hold the SQLite commands before they're sent
using var command = connection.CreateCommand();
//Defining the actual command we want to send

//SELECT    get only from the name column
//FROM      in the users table
//WHERE     get the row of the id we define 
//$id is placeholder, helps prevent SQLite injection attacks, better than straight user input.
command.CommandText = """
    SELECT name
    FROM user
    WHERE id = $id
""";

//Replaces the $id with the id variable, safer for user input this way
command.Parameters.AddWithValue("$id", 1);

//Runs the command and returns the results
using var reader = command.ExecuteReader();

//go through all data provided, in this case just one since id is unique
while (reader.Read())
{
    var name = reader.GetString(0);

    Console.WriteLine($"Hello, {name}!");
}