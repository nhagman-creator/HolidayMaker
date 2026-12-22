using MySqlConnector;

namespace HolidayMaker.Repositories;

public class BookingRepository(MySqlConnection connection)
{

    // 3) BOOKINGS:
    // A. READ and RETURN all bookings for one customer (several rows = a list with objects, empty list if none)
    public async Task<List<Booking>> GetCustomerBookingsAsync(int customerId)
    {
        await using var command = new MySqlCommand(
            """
        SELECT Booking_number, Hotel, Room, Check_in, Check_out, Persons, Total
        FROM view_customer_bookings
        WHERE Customer_id = @customer_id
        ORDER BY Check_in;
        """, connection);
        command.Parameters.AddWithValue("@customer_id", customerId);

        await command.PrepareAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var bookings = new List<Booking>();

        while (await reader.ReadAsync())
        {
            bookings.Add(new Booking(
                reader.GetUInt64("Booking_number"),
                reader.GetString("Hotel"),
                reader.GetString("Room"),
                reader.GetDateOnly("Check_in"),
                reader.GetDateOnly("Check_out"),
                reader.GetByte("Persons"),
                reader.GetDecimal("Total")));
        }
        return bookings;
    }

    // B. CREATE a new booking, SAVE dates and persons, RETURN booking_number, total_price (nights * price/night)

    // C. UPDATE number of occupants in a booking

    // D. DELETE booking (Cancel booking)
}