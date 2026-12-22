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

// The customer the operator is currently working with (shared by all menu choices)
Customer? selectedCustomer = null;

// Implemented menu-loop, similar to an existing one in another project: https://github.com/MAIMA26-Kunskapskontroll-3-grupp2/BlackJack
//----------------- MENU LOOP ----------------------
while (true)
{
    Console.WriteLine();
    Console.WriteLine("===== HOLIDAY MAKER =====");
    if (selectedCustomer is null)
        Console.WriteLine("Ingen kund vald");
    else
        Console.WriteLine($"Vald kund: {selectedCustomer.name} (id {selectedCustomer.id})");
    Console.WriteLine("1. Registrera ny kund");
    Console.WriteLine("2. Välj kund");
    Console.WriteLine("3. Sök lediga rum och boka");
    Console.WriteLine("4. Visa kundens bokningar");
    Console.WriteLine("5. Ändra antal personer i en bokning");
    Console.WriteLine("6. Avboka");
    Console.WriteLine("0. Avsluta");
    Console.Write("Välj: ");
    string? choice = Console.ReadLine()?.Trim();

    if (choice == "0")
        break;

    try
    {
        switch (choice)
        {
            case "1": await RegisterCustomerAsync(); break;
            case "2": await ChooseCustomerAsync(); break;
            case "3": await SearchAndBookAsync(); break;
            case "4": await PrintBookingsAsync(); break;
            case "5": await ChangeOccupantsAsync(); break;
            case "6": await CancelAsync(); break;
            default: Console.WriteLine("Ogiltigt val, ange 0-6."); break;
        }
    }
    catch (MySqlException ex)
    {
        // Unexpected database error: show it and go back to the menu instead of crashing
        Console.WriteLine($"Databasfel: {ex.Message}");
    }
}

Console.WriteLine("Programmet avslutas.");

//----------------- MENU CHOICES ----------------------

// 1. Register a new customer (reads the input, validate, then insert), and select the new customer directly
async Task RegisterCustomerAsync()
{
    string name = ReadRequired("Namn: ");
    string address = ReadRequired("Adress: ");
    string email = ReadRequired("E-post: ");
    string phone = ReadRequired("Telefon: ");

    int? newId = await customerRepository.CreateCustomerAsync(name, address, email, phone);

    if (newId is null)
    {
        Console.WriteLine("E-postadressen är redan registrerad.");
        return;
    }

    selectedCustomer = await customerRepository.GetCustomerAsync(newId.Value);
    Console.WriteLine($"Ny kund registrerad och vald: {selectedCustomer?.name} (id {newId})");
}

// 2. Search for a customer by name, then choose one by id
async Task ChooseCustomerAsync()
{
    Console.Write("Sök på namn (tomt = visa alla): ");
    string search = Console.ReadLine()?.Trim() ?? "";

    List<Customer> customers = await customerRepository.SearchCustomersAsync(search);
    if (customers.Count == 0)
    {
        Console.WriteLine("Ingen kund hittades.");
        return;
    }

    foreach (Customer c in customers)
    {
        Console.WriteLine($"{c.id,-4} {c.name,-25} {c.email,-30} {c.phone}");
    }

    int customerId = ReadInt("Ange kund-id: ", 1);
    Customer? found = await customerRepository.GetCustomerAsync(customerId);

    if (found is null)
    {
        Console.WriteLine("Ingen kund med det id:t.");
        return;
    }

    selectedCustomer = found;
    Console.WriteLine($"Vald kund: {selectedCustomer.name}");
}

// 3. Search for available rooms, and book one for the selected customer
async Task SearchAndBookAsync()
{
    if (selectedCustomer is null)
    {
        Console.WriteLine("Välj en kund först (val 1 eller 2).");
        return;
    }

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
        return;
    }

    Console.WriteLine($"{"Id",-4} {"Boende",-38} {"Ort",-8} {"Rum",-5} {"Pers",4} {"Pris/natt",10} {"Omdöme",7}");
    foreach (Room room in rooms)
    {
        string rating = room.rating?.ToString("0.0") ?? "–";
        Console.WriteLine($"{room.room_id,-4} {room.hotel_name,-38} {room.municipality,-8} {room.room_number,-5} {room.capacity,4} {room.price,10:0} {rating,7}");
    }

    // Operator picks a room from the search result by its id
    ushort roomId = (ushort)ReadInt("Välj rum (Id): ", 1);
    if (!rooms.Any(r => r.room_id == roomId))
    {
        Console.WriteLine("Rummet finns inte i sökresultatet.");
        return;
    }

    Booking? confirmation = await bookingRepository.CreateBookingAsync(
        selectedCustomer.id, roomId, startDate, endDate, guests);

    if (confirmation is null)
        Console.WriteLine("Bokningen kunde inte genomföras: rummet är inte längre ledigt eller för litet.");
    else
        Console.WriteLine($"Bokning bekräftad! Bokningsnummer: {confirmation.booking_number}, totalpris: {confirmation.total_price:0} kr");
}

// 4. Show the selected customer's bookings. RETURN true if there are any
async Task<bool> PrintBookingsAsync()
{
    if (selectedCustomer is null)
    {
        Console.WriteLine("Välj en kund först (val 1 eller 2).");
        return false;
    }

    List<Booking> bookings = await bookingRepository.GetCustomerBookingsAsync(selectedCustomer.id);

    if (bookings.Count == 0)
    {
        Console.WriteLine("Kunden har inga bokningar.");
        return false;
    }

    Console.WriteLine($"{"Nr",-4} {"Boende",-38} {"Rum",-5} {"In",-10} {"Ut",-10} {"Pers",4} {"Totalt",10}");
    foreach (Booking b in bookings)
    {
        Console.WriteLine($"{b.booking_number,-4} {b.hotel_name,-38} {b.room_number,-5} {b.start_date:yyyy-MM-dd} {b.end_date:yyyy-MM-dd} {b.occupants,4} {b.total_price,10:0}");
    }
    return true;
}

// 5. Change number of guests in a booking: show the bookings first, then ask
async Task ChangeOccupantsAsync()
{
    if (!await PrintBookingsAsync() || selectedCustomer is null)
        return;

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
}

// 6. Cancel a booking: show the bookings first, then ask
async Task CancelAsync()
{
    if (!await PrintBookingsAsync() || selectedCustomer is null)
        return;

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
