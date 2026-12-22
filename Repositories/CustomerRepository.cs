using MySqlConnector;

namespace HolidayMaker.Repositories;

public class CustomerRepository(MySqlConnection connection)
{
    // 1) CUSTOMERS:

    // A. READ and RETURN all Customers (several rows = a list with objects)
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

    // B. READ and RETURN one Customer - one row = one object, or null when ID is missing
    public async Task<Customer?> GetCustomerAsync(int id)
    {
        await using var command = new MySqlCommand(
            "SELECT id, name, address, email, phone FROM customers WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);

        await command.PrepareAsync();
        await using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Customer(
                reader.GetInt32("id"),
                reader.GetString("name"),
                reader.GetString("address"),
                reader.GetString("email"),
                reader.GetString("phone"));
        }
        return null;

    }

    // C. CREATE a new customer, and RETURN the new customer ID, or null if the email already exists
    public async Task<int?> CreateCustomerAsync(string name, string address, string email, string phone)
    {
        await using var command = new MySqlCommand(
            "INSERT INTO customers (name, address, email, phone) VALUES (@name, @address, @email, @phone);", connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@address", address);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@phone", phone);
        await command.PrepareAsync();

        try
        {
            await command.ExecuteNonQueryAsync();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return null;    // email already exists
        }

        return checked((int)command.LastInsertedId);
    }

    // D. SEARCH customers by name (several rows = a list with objects, empty list if no match)
    public async Task<List<Customer>> SearchCustomersAsync(string search)
    {
        await using var command = new MySqlCommand(
            "SELECT id, name, address, email, phone FROM customers WHERE name LIKE @search ORDER BY name;", connection);
        command.Parameters.AddWithValue("@search", $"%{search}%");

        await command.PrepareAsync();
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