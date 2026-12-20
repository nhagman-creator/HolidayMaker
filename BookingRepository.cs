using MySqlConnector;

public class BookingRepository(MySqlConnection connection)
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

    // B. READ and RETURN one Customer (one row = one object, or null when ID is missing)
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

    // C. CREATE a new customer, and RETURN the new customer ID
    public async Task<int> CreateCustomerAsync(string name, string address, string email, string phone)
    {
        await using var command = new MySqlCommand(
            "INSERT INTO customers (name, address, email, phone) VALUES (@name, @address, @email, @phone);", connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@address", address);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@phone", phone);
        await command.PrepareAsync();
        await command.ExecuteNonQueryAsync();
        return checked((int)command.LastInsertedId);
    }

    // 2) ROOMS:

    // A. READ and RETURN available rooms (several rows = a list with objects)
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
    // 3) BOOKINGS:

    // A. READ and RETURN all bookings from a customer (several rows = a list with objects)
    // NOTE: The sum of all prices for all bookings is returned

    // B. CREATE a new booking, SAVE dates and persons, RETURN booking_number, total_price (nights * price/night)

    // C. UPDATE number of occupants in a booking

    // D. UPDATE booking_status (Cancel booking)


}