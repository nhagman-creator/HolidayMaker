using MySqlConnector;

namespace HolidayMaker.Repositories;

public class BookingRepository(MySqlConnection connection)
{

    // 3) BOOKINGS:

    // A. READ and RETURN all bookings from a customer (several rows = a list with objects)
    // NOTE: The sum of all prices for all bookings is returned

    // B. CREATE a new booking, SAVE dates and persons, RETURN booking_number, total_price (nights * price/night)

    // C. UPDATE number of occupants in a booking

    // D. DELETE booking (Cancel booking)


}