using MySqlConnector;

// CONNECTION TO THE DATABASE
// Server=123.0.4.5;Port=3306;Database=shoppy;User ID=root;Password=rootroot;UseAffectedRows=false;

// Sensitive information that should not be here - could be easily set with UserSecrets (as for another more recent school assignment "SimpleAuctions"), but not handled in this current school assignment, as according to the instructions
string connectionString = "Server=localhost;Database=HolidayMaker;User ID=root;Password=kurslosenord;UseAffectedRows=false;";

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

// REPOSITORY (klass med databas-queries)
var repository = new BookingRepository(connection);


// USES repositories to get the data

// 1. READ: get all customers as a list.
List<Customer> customers = await repository.GetCustomersAsync();
Console.WriteLine("Alla kunder:");
foreach (Customer customer in customers)
{
    Console.WriteLine(customer);
}

// 2. CREATE: a customer and read the new id in the database.
int newId = await repository.CreateCustomerAsync("Laban Lindqvist", "Östergatan 8, 211 34 Malmö, Sweden", "laban.lindqvist@example.se", "+46 70-174 06 17");
Console.WriteLine($"Ny kund med id: {newId}");

// Check inputs when implemented in a menu: Null is not allowed
if (string.IsNullOrWhiteSpace(name)) { Console.WriteLine("Name is required."); /* ask again */ }
if (string.IsNullOrWhiteSpace(address)) { Console.WriteLine("Name is required."); /* ask again */ }
if (string.IsNullOrWhiteSpace(email)) { Console.WriteLine("Name is required."); /* ask again */ }
if (string.IsNullOrWhiteSpace(phone)) { Console.WriteLine("Name is required."); /* ask again */ }

// 3. READ: and store the new customer as an object.
Customer? created = await repository.GetCustomerAsync(newId);
Console.WriteLine(created is null ? "Kunden saknas." : created.ToString());