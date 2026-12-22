using MySqlConnector;
using HolidayMaker.Repositories;

// Sensitive information that should not be here - could be easily set with UserSecrets (as for another more recent school assignment "SimpleAuctions"), but not handled in this current school assignment, as according to the instructions
string connectionString = "Server=localhost;Database=HolidayMaker;User ID=root;Password=kurslosenord;UseAffectedRows=false;";

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

// REPOSITORY (klass med databas-queries)
var customerRepository = new CustomerRepository(connection);


// USES repositories to get the data

// 1. READ: all customers
List<Customer> customers = await customerRepository.GetCustomersAsync();
Console.WriteLine("Alla kunder:");
foreach (Customer customer in customers)
{
    Console.WriteLine(customer);
}

// 2. CREATE: read input, validate, then insert
string name = ReadRequired("Namn: ");
string address = ReadRequired("Adress: ");
string email = ReadRequired("E-post: ");
string phone = ReadRequired("Telefon: ");

int? newId = await customerRepository.CreateCustomerAsync(name, address, email, phone);

if (newId is null)
{
    Console.WriteLine("E-postadressen är redan registrerad.");
}
else
{
    // 3. READ: the new customer
    Customer? created = await customerRepository.GetCustomerAsync(newId.Value);
    Console.WriteLine(created is null ? "Kunden saknas." : $"Ny kund: {created}");
}

// Asks again until the user types something that is not empty or only spaces
static string ReadRequired(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(input))
            return input.Trim();
        Console.WriteLine("Fältet får inte vara tomt.");
    }
}