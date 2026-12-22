using MySqlConnector;

namespace HolidayMaker.Repositories;

public class BookingRepository(MySqlConnection connection)
{
    // A. CREATE a new booking if the room is free and big enough, and RETURN the new booking as confirmation (null if rejected)
    public async Task<Booking?> CreateBookingAsync(int customerId, ushort roomId, DateOnly startDate, DateOnly endDate, int guests)
    {
        // 1. INSERT only if the group fits and the room is free for the whole period
        await using var insertCommand = new MySqlCommand(
            """
        INSERT INTO bookings (customer_id, number_of_occupants, room_id, start_date, end_date)
        SELECT @customer_id, @guests, r.id, @start_date, @end_date
        FROM rooms AS r
        WHERE r.id = @room_id
          AND @guests <= r.max_occupants
          AND NOT EXISTS (
              SELECT 1
              FROM bookings AS b
              WHERE b.room_id = @room_id
                AND b.start_date < @end_date
                AND b.end_date > @start_date
          );
        """, connection);
        insertCommand.Parameters.AddWithValue("@customer_id", customerId);
        insertCommand.Parameters.AddWithValue("@guests", guests);
        insertCommand.Parameters.AddWithValue("@room_id", roomId);
        insertCommand.Parameters.AddWithValue("@start_date", startDate);
        insertCommand.Parameters.AddWithValue("@end_date", endDate);

        await insertCommand.PrepareAsync();
        int rows = await insertCommand.ExecuteNonQueryAsync();

        // 2. 0 rows = rejected (room taken, too many people, or room id does not exist)
        if (rows == 0)
            return null;

        // 3. READ the new booking from the view: booking number and total price (nights * price per night)
        await using var selectCommand = new MySqlCommand(
            """
        SELECT Booking_number, Hotel, Room, Check_in, Check_out, Persons, Total
        FROM view_customer_bookings
        WHERE Booking_number = @booking_number;
        """, connection);
        selectCommand.Parameters.AddWithValue("@booking_number", insertCommand.LastInsertedId);

        await selectCommand.PrepareAsync();
        await using var reader = await selectCommand.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Booking(
                reader.GetUInt64("Booking_number"),
                reader.GetString("Hotel"),
                reader.GetString("Room"),
                reader.GetDateOnly("Check_in"),
                reader.GetDateOnly("Check_out"),
                reader.GetByte("Persons"),
                reader.GetDecimal("Total"));
        }
        return null;
    }

    // B. READ and RETURN all bookings for one customer (several rows = a list with objects, empty list if none)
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

    // C. UPDATE number of occupants in a booking, only if the new number fits in the booked room
    //    RETURN true if updated, false if rejected (booking not found for this customer, or too many people)
    public async Task<bool> UpdateOccupantsAsync(ulong bookingNumber, int customerId, int newOccupants)
    {
        await using var command = new MySqlCommand(
            """
        UPDATE bookings AS b
        INNER JOIN rooms AS r ON r.id = b.room_id
        SET b.number_of_occupants = @new_occupants
        WHERE b.booking_number = @booking_number
          AND b.customer_id = @customer_id
          AND @new_occupants <= r.max_occupants;
        """, connection);
        command.Parameters.AddWithValue("@new_occupants", newOccupants);
        command.Parameters.AddWithValue("@booking_number", bookingNumber);
        command.Parameters.AddWithValue("@customer_id", customerId);

        await command.PrepareAsync();
        int rows = await command.ExecuteNonQueryAsync();

        return rows == 1;
    }

    // D. DELETE a booking (cancel), the room becomes available again for that period
    //    RETURN true if deleted, false if no booking with that number exists for this customer
    public async Task<bool> CancelBookingAsync(ulong bookingNumber, int customerId)
    {
        await using var command = new MySqlCommand(
            """
        DELETE FROM bookings
        WHERE booking_number = @booking_number
          AND customer_id = @customer_id;
        """, connection);
        command.Parameters.AddWithValue("@booking_number", bookingNumber);
        command.Parameters.AddWithValue("@customer_id", customerId);

        await command.PrepareAsync();
        int rows = await command.ExecuteNonQueryAsync();

        return rows == 1;
    }
}