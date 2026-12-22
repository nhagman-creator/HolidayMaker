#### **Date:**          22 Dec 2026
#### **Program:**       MAI26MA
#### **Course:**        Databaser och informationsstrukturer
#### **Assignment:**    Holiday Maker - individuell projektuppgift
#### **Description:**   Console application in C# with a relational MySQL database, used by a travel agency operator to book holiday accommodation for customers over the phone

## Description

**Goal:**
A travel agency operator helps customers to book holiday accommodation (hotels) over the phone. The operator needs to be able to register customers, find available rooms, and manage the customers' bookings. The focus of the assignment is the design of the database, the SQL queries, and how the application uses the database. A simple console menu with follow-up questions is used as the user interface.

All data is stored in a MySQL database. The application sends explicit, parameterized SQL queries to the database, and lets the database handle all searching, filtering and sorting.

**Requirements:**
1. MySQL 8.0.16 or later (CHECK constraints are only enforced from version 8.0.16)
2. .NET 10 SDK
3. A database client, e.g. MySQL Workbench, DBeaver, or VS Code with a MySQL extension

The NuGet package `MySqlConnector` is downloaded automatically when the project is built.

**Creating the database:**
1. Open `holidaymaker.sql` in a database client that is connected to the MySQL server
2. Run the whole script

The script consists of three parts: (I) the database `HolidayMaker` is created (with the character set `utf8mb4`, to support the Swedish letters å, ä and ö), and all tables are created with primary keys, foreign keys, and NOT NULL, UNIQUE and CHECK constraints, (II) test data is inserted, and (III) the two views used by the application are created.

**Note:** The script drops and recreates all tables. Running it again resets the database to the original test data, which means that all bookings made in the application will be lost.

The file `databaseQueries.sql` is not needed to run the application. It contains the same SQL queries that are used in the application, written with `SET @parameter` so that they can be tested in a database client. Some of these queries insert, update or delete data.

**Setting up the connection:**
The connection string is found at the top of `Program.cs`:

```csharp
string connectionString = "Server=localhost;Database=HolidayMaker;User ID=root;Password=kurslosenord;UseAffectedRows=false;";
```

Change `User ID` and `Password` to your own MySQL user, and `Server` if the database is not running locally. The setting `UseAffectedRows=false` should be kept, since the application depends on it when the number of guests in a booking is changed (a booking that is found, but not changed, still counts as updated).

**Note:** The password is stored in plain text in the code, since the assignment does not require otherwise. In a real project it should be stored outside the code, e.g. with User Secrets or an environment variable.

**Starting the program from VS Code:**
1. Install the .NET 10 SDK
2. Open a terminal in the project folder where `HolidayMaker.csproj` is located
3. Run the command `dotnet run`

## Program components

**Menu.** When the program starts, the operator will see a main menu with the following options: (I) Registrera ny kund/register a new customer, (II) Välj kund/choose a customer, (III) Sök lediga rum och boka/search for available rooms and book, (IV) Visa kundens bokningar/show the customer's bookings, (V) Ändra antal personer i en bokning/change the number of guests in a booking, (VI) Avboka/cancel a booking, and (0) Avsluta/exit. The currently selected customer is always shown above the menu. Options III-VI require that a customer has been selected first, either by registering a new customer (who is then selected directly) or by choosing an existing one.

**Customers.** A new customer is registered with name, address, email and phone number. An empty field is not accepted, and an email address can only be registered once. An existing customer is chosen by searching on (part of) the name, or by leaving the search empty to list all customers, and then entering the customer's id.

**Search and booking.** The operator enters a municipality (town), a check-in date, a check-out date and the number of guests. The search can be combined with four optional filters: (I) the hotel must have a pool, (II) the hotel must have a restaurant, (III) maximum distance to the beach, and (IV) maximum distance to the city center (both in meters, an empty answer means that the filter is not used). The result can be sorted by price per night (lowest first) or by the hotel's rating (highest first), and shows hotel, municipality, room, capacity, price and rating. The operator then books a room from the result by entering its id, and a confirmation with booking number and total price (number of nights × price per night) is shown.

**Bookings.** The selected customer's bookings are shown with booking number, hotel, room, dates, number of guests and total price. From this list, the operator can change the number of guests in a booking, or cancel a booking. A cancelled booking is deleted from the database, and the room can then be booked again for that period.

**Input handling.** All input is validated before it is used. Incorrect input (e.g. letters instead of numbers, empty fields, or dates outside the allowed period) results in a message and a new question, and does not end the program. Unexpected database errors are caught, shown as a message, and the operator is returned to the main menu.

## Rules for dates and availability

1) Only dates in December 2026 can be booked. The last possible check-in date is 31 Dec 2026, and the last possible check-out date is 1 Jan 2027
2) The check-out date must be after the check-in date. A booking from 10 to 13 December covers three nights
3) The check-out day does not occupy the room. A customer can therefore check out on the same day as the next customer checks in
4) A room is only shown, and can only be booked, if it is available during the whole period and has enough capacity for the whole group (all guests count equally)
5) Availability is checked again when the booking is saved, in the same SQL statement that saves it. A room can thereby not be double-booked, even if it was booked by someone else after the search
6) A new number of guests must fit in the booked room
7) A change or a cancellation can only be made for the selected customer's own bookings

## Database

The database consists of six tables and two views.

**customers** - Name and contact details for each customer. The email address is unique.

**hotels** - Name, address, municipality, distance to the beach and to the city center (in meters), and rating (1-5, or empty if the hotel has no rating yet).

**rooms** - The bookable rooms. Each room belongs to one hotel, and has a room number (unique within the hotel), a maximum number of guests and a price per night.

**amenities and hotels_x_amenities** - The facilities (pool and restaurant), and which hotel has which facility. A hotel can have several facilities, and a facility can exist at several hotels (a many-to-many relationship), which is why a separate linking table is used.

**bookings** - Each booking belongs to one customer and one room, and stores the dates and the number of guests. A customer can have several bookings. The total price is not stored, since it can always be calculated from the dates and the room's price per night (to avoid storing the same information twice).

**view_all_rooms** - All rooms joined with their hotel and facilities. Used by the search for available rooms.

**view_customer_bookings** - All bookings joined with customer, room and hotel, including the calculated total price. Used to show a customer's bookings, and for the booking confirmation.

The E/R diagram (`ER-diagram.pdf`) shows all tables, primary keys, foreign keys and relationships. The source of the diagram, together with a description of each relationship, is found in `ER-diagram.md`.

## Classes and how they work together

**Program** - Opens the connection to the database, creates the three repositories, and runs the main menu. Each menu option is handled by its own local function, and all input is read through helper methods that ask again until the input is valid.

**CustomerRepository** - Contains the SQL queries for customers: search by name, get one customer by id, and register a new customer.

**RoomRepository** - Contains the SQL query for the search for available rooms, including the optional filters and the sorting.

**BookingRepository** - Contains the SQL queries for bookings: create a booking (with the availability and capacity check), show a customer's bookings, change the number of guests, and cancel a booking.

**Customer, Room and Booking** - Records that represent one row of the result from a query. The repositories return these objects to `Program`, which displays them in the console.

All SQL queries are parameterized (`@parameter` with `AddWithValue`), which means that the operator's input is never inserted directly into the SQL text. This protects the database against SQL injection.

## Test data

The test data consists of 10 hotels in two municipalities (Malmö and Lund), 80 rooms for 1-4 guests, 10 fictional customers, and 25 bookings with varying dates and lengths in December 2026. Prices, ratings, distances and facilities vary between the hotels.

Some examples that are useful when testing the program:

1) **Customer 8** (Anna Karlsson) has 5 bookings
2) **Customer 4, booking 1** is in room 66 (Elite Hotel Ideon), which holds 2 guests. Changing the number of guests to 2 is accepted, while 3 is rejected
3) **Room 75** (Grand Hotel Lund) has one booking that ends on 25 Dec 2026 (booking 20), and another one that starts on the same day (booking 25), i.e. a customer that checks in on the same day as the previous customer checks out
4) **Grand Hotel Lund** has no rating yet, and is therefore shown last when the result is sorted by rating
5) **Comfort Hotel Malmö** has neither a pool nor a restaurant