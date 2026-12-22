using MySqlConnector;

namespace HolidayMaker.Repositories;

public class RoomRepository(MySqlConnection connection)
{
    // A. SEARCH available rooms with optional filters and sorting (several rows = a list with objects, empty list if no match)
    //    max_dist_to_BeachM / max_dist_to_CenterM: null = filter not used
    //    sortByRating: false = price (lowest first), true = rating (highest first)
    public async Task<List<Room>> SearchAvailableRoomsAsync(
        string municipality, DateOnly startDate, DateOnly endDate, int guests,
        bool needPool, bool needRestaurant, int? maxBeachM, int? maxCenterM, bool sortByRating)
    {
        await using var command = new MySqlCommand(
            """
            SELECT r.hotel, r.municipality, r.room_id, r.room, r.capacity, r.price, r.rating
            FROM view_all_rooms AS r
            WHERE @start_date < @end_date
              AND r.municipality = @municipality
              AND r.capacity >= @guests
              AND NOT EXISTS (
                  SELECT 1
                  FROM bookings AS b
                  WHERE b.room_id = r.room_id
                    AND b.start_date < @end_date
                    AND b.end_date > @start_date
              )
              AND (@need_pool = 0 OR r.has_pool = 1)
              AND (@need_restaurant = 0 OR r.has_restaurant = 1)
              AND (@max_beach_m IS NULL OR r.beach_m <= @max_beach_m)
              AND (@max_center_m IS NULL OR r.city_center_m <= @max_center_m)
            ORDER BY
              CASE WHEN @sort = 'price' THEN r.price END ASC,
              CASE WHEN @sort = 'rating' THEN r.rating END DESC,
              r.price ASC;
            """, connection);

        command.Parameters.AddWithValue("@municipality", municipality);
        command.Parameters.AddWithValue("@start_date", startDate);
        command.Parameters.AddWithValue("@end_date", endDate);
        command.Parameters.AddWithValue("@guests", guests);
        command.Parameters.AddWithValue("@need_pool", needPool ? 1 : 0);
        command.Parameters.AddWithValue("@need_restaurant", needRestaurant ? 1 : 0);
        command.Parameters.AddWithValue("@max_beach_m", (object?)maxBeachM ?? DBNull.Value);
        command.Parameters.AddWithValue("@max_center_m", (object?)maxCenterM ?? DBNull.Value);
        command.Parameters.AddWithValue("@sort", sortByRating ? "rating" : "price");

        await command.PrepareAsync();
        await using var reader = await command.ExecuteReaderAsync();

        var rooms = new List<Room>();

        while (await reader.ReadAsync())
        {
            rooms.Add(new Room(
                reader.GetString("hotel"),
                reader.GetString("municipality"),
                reader.GetUInt16("room_id"),
                reader.GetString("room"),
                reader.GetByte("capacity"),
                reader.GetDecimal("price"),
                reader.IsDBNull(reader.GetOrdinal("rating")) ? null : reader.GetDecimal("rating")));
        }
        return rooms;
    }
}