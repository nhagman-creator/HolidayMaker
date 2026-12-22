using MySqlConnector;

namespace HolidayMaker.Repositories;

// 2) ROOMS:

// A. READ and RETURN available rooms (several rows = a list with objects)
public class RookingRepository(MySqlConnection connection)
{
    public async Task<List<Customer>> GetCustomersAsync()
    {
        await using var command = new MySqlCommand(
            "SELECT id, name, address, email, phone FROM customers ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();

        var customers = new List<Customer>();

        while (await reader.ReadAsync())
        {
            customers.Add(new Customer(
                reader.GetInt32("id"),
                reader.GetString("name"),
                reader.GetString("address"),
                reader.GetString("email"),
                reader.GetString("phone")));
        }
        return customers;
    }
}