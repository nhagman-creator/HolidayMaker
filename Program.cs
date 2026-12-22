using MySqlConnector;
using HolidayMaker.Repositories;

// Sensitive information that should not be here - could be easily set with UserSecrets (as for another more recent school assignment "SimpleAuctions"), but not handled in this current school assignment, as according to the instructions
string connectionString = "Server=localhost;Database=HolidayMaker;User ID=root;Password=kurslosenord;UseAffectedRows=false;";

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

// REPOSITORY (klass med databas-queries)
var customerRepository = new CustomerRepository(connection);
var roomRepository = new RoomRepository(connection);
var bookingRepository = new BookingRepository(connection);

// USES repositories to get the data

// 1A. READ: Operator list all customers
List<Customer> customers = await customerRepository.GetCustomersAsync();
Console.WriteLine("Alla kunder:");
foreach (Customer customer in customers)
{
    Console.WriteLine(customer);
}

// 1B. CREATE: Operator creates a new customer (reads the input, validate, then insert)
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
    // 1C. read the new customer
    Customer? created = await customerRepository.GetCustomerAsync(newId.Value);
    Console.WriteLine(created is null ? "Kunden saknas." : $"Ny kund: {created}");
}

// 1D. Operator chooses an existing customer by id
Customer? selectedCustomer = null;
while (selectedCustomer is null)
{
    int customerId = ReadInt("Ange kund-id: ", 1);
    selectedCustomer = await customerRepository.GetCustomerAsync(customerId);
    if (selectedCustomer is null)
        Console.WriteLine("Ingen kund med det id:t.");
}
Console.WriteLine($"Vald kund: {selectedCustomer.name}");

// 2. SEARCH: Operator search for available rooms
string municipality = ReadRequired("Ort: ");

DateOnly startDate = ReadDate("Incheckning (ÅÅÅÅ-MM-DD): ", new DateOnly(2026, 12, 31));
DateOnly endDate = ReadDate("Utcheckning (ÅÅÅÅ-MM-DD): ", new DateOnly(2027, 1, 1));
while (endDate <= startDate)
{
    Console.WriteLine("Utcheckning måste vara efter incheckning.");
    endDate = ReadDate("Utcheckning (ÅÅÅÅ-MM-DD): ", new DateOnly(2027, 1, 1));
}

int guests = ReadInt("Antal personer: ", 1);
bool needPool = ReadYesNo("Måste ha pool? (j/n): ");
bool needRestaurant = ReadYesNo("Måste ha restaurang? (j/n): ");
int? maxBeachM = ReadOptionalInt("Max avstånd till strand i meter (tomt = spelar ingen roll): ");
int? maxCenterM = ReadOptionalInt("Max avstånd till centrum i meter (tomt = spelar ingen roll): ");
bool sortByRating = ReadYesNo("Sortera efter omdöme? (j = omdöme, n = pris): ");

List<Room> rooms = await roomRepository.SearchAvailableRoomsAsync(
    municipality, startDate, endDate, guests,
    needPool, needRestaurant, maxBeachM, maxCenterM, sortByRating);

if (rooms.Count == 0)
{
    Console.WriteLine("Inga lediga rum matchar sökningen.");
}
else
{
    Console.WriteLine($"{"Id",-4} {"Boende",-38} {"Ort",-8} {"Rum",-5} {"Pers",4} {"Pris/natt",10} {"Omdöme",7}");
    foreach (Room room in rooms)
    {
        string rating = room.rating?.ToString("0.0") ?? "–";
        Console.WriteLine($"{room.room_id,-4} {room.hotel_name,-38} {room.municipality,-8} {room.room_number,-5} {room.capacity,4} {room.price,10:0} {rating,7}");
    }

    // 3. Operator picks a room from the search result by its id
    ushort roomId = (ushort)ReadInt("Välj rum (Id): ", 1);
    if (!rooms.Any(r => r.room_id == roomId))
    {
        Console.WriteLine("Rummet finns inte i sökresultatet.");
    }
    else
    {
        Booking? confirmation = await bookingRepository.CreateBookingAsync(
            selectedCustomer.id, roomId, startDate, endDate, guests);

        if (confirmation is null)
            Console.WriteLine("Bokningen kunde inte genomföras: rummet är inte längre ledigt eller för litet.");
        else
            Console.WriteLine($"Bokning bekräftad! Bokningsnummer: {confirmation.booking_number}, totalpris: {confirmation.total_price:0} kr");
    }
}

// 4. SHOW bookings: Operator show all bokkings from a specific customer
List<Booking> bookings = await bookingRepository.GetCustomerBookingsAsync(selectedCustomer.id);

if (bookings.Count == 0)
{
    Console.WriteLine("Kunden har inga bokningar.");
}
else
{
    Console.WriteLine($"{"Nr",-4} {"Boende",-38} {"Rum",-5} {"In",-10} {"Ut",-10} {"Pers",4} {"Totalt",10}");
    foreach (Booking b in bookings)
    {
        Console.WriteLine($"{b.booking_number,-4} {b.hotel_name,-38} {b.room_number,-5} {b.start_date:yyyy-MM-dd} {b.end_date:yyyy-MM-dd} {b.occupants,4} {b.total_price,10:0}");
    }

    // 5. Change number of guests in a booking
    ulong bookingNumber = (ulong)ReadInt("Ange bokningsnummer: ", 1);
    int newOccupants = ReadInt("Nytt antal personer: ", 1);

    bool updated = await bookingRepository.UpdateOccupantsAsync(bookingNumber, selectedCustomer.id, newOccupants);

    if (updated)
    {
        Console.WriteLine("Antal personer har ändrats.");
    }
    else
    {
        Console.WriteLine("Ändringen kunde inte genomföras: bokningen finns inte för kunden, eller rummet är för litet.");
    }

    // 6. Cancel a booking
    ulong cancelNumber = (ulong)ReadInt("Ange bokningsnummer att avboka: ", 1);

    bool cancelled = await bookingRepository.CancelBookingAsync(cancelNumber, selectedCustomer.id);

    if (cancelled)
    {
        Console.WriteLine("Bokningen är avbokad.");
    }
    else
    {
        Console.WriteLine("Avbokningen kunde inte genomföras: bokningen finns inte för kunden.");
    }
}

//----------------- HELPER METHODS ----------------------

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

// Asks again until the input is a valid date between 2026-12-01 and maxDate
static DateOnly ReadDate(string prompt, DateOnly maxDate)
{
    while (true)
    {
        Console.Write(prompt);
        if (DateOnly.TryParse(Console.ReadLine(), out DateOnly date)
            && date >= new DateOnly(2026, 12, 1) && date <= maxDate)
            return date;
        Console.WriteLine($"Ange ett datum mellan 2026-12-01 och {maxDate:yyyy-MM-dd}.");
    }
}

// Asks again until the input is a whole number >= min
static int ReadInt(string prompt, int min)
{
    while (true)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out int value) && value >= min)
            return value;
        Console.WriteLine($"Ange ett heltal, minst {min}.");
    }
}

// Empty input = null (filter not used), otherwise a whole number >= 0
static int? ReadOptionalInt(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input))
            return null;
        if (int.TryParse(input, out int value) && value >= 0)
            return value;
        Console.WriteLine("Ange ett heltal, eller lämna tomt.");
    }
}

// j = true, n = false, asks again for anything else
static bool ReadYesNo(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine()?.Trim().ToLower();
        if (input == "j") return true;
        if (input == "n") return false;
        Console.WriteLine("Svara j eller n.");
    }
}