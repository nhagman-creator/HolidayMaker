#### **Date:**          22 Dec 2026
#### **Program:**       MAI26MA
#### **Course:**        Databaser och informationsstrukturer
#### **Assignment:**    Holiday Maker - individuell projektuppgift
#### **Description:**   Manual tests of the database and the console application

## Description

**Goal:**
To verify that the solution follows the rules in the assignment, i.e. that the search for available rooms, the bookings, the changes and the cancellations work as intended, and that the data remains in the database after the application has been restarted. All tests were performed by AI by input from a text-file (except the required manual tests as described in "individual part.pdf"), by running the SQL queries in `databaseQueries.sql` in a database client.

**Preconditions:**
1. `holidaymaker.sql` has been run from start to finish directly before the tests, so that the database contains the original test data
2. The tests are performed in the order below, since some tests depend on the bookings created in earlier tests (e.g. test 7 cancels the booking that is created in test 2)

**Note:** Booking numbers 1-25 belong to the test data. The first booking that is created during the tests will get booking number 26.

**Test environment:** MySQL 8.4 (Docker container), .NET 10, Windows 11. The console application was started with `dotnet run`, and the input for each test was given to the program line by line, exactly as an operator would type it (letters, numbers, dates and empty lines), with the input redirected from a text file. The SQL tests were run with the `mysql` client in the database container.

## Test results

| # | What is tested | How it was tested | Expected result | Actual result | Pass |
|---|---|---|---|---|---|
| 1 | A free room is shown, and an occupied room is filtered out | Menu 3: Lund, 2026-12-20 to 2026-12-22, 4 guests, no filters, sorted by price | Rooms 69, 62, 63, 73 and 80 are shown (in that order). Room 70 (booking 21, 21-27 Dec) and room 75 (booking 20, 18-25 Dec) are **not** shown | Rooms 69, 62, 63, 73 and 80 were shown, in that order. Rooms 70 and 75 were not shown | ✔ |
| 2 | A room can be booked on the same day as the previous customer checks out | Customer 8 selected. Menu 3: Lund, 2026-12-18 to 2026-12-20, 1 guest, no filters. Book room 80 (booking 11 checks out on 18 Dec) | Room 80 is shown and can be booked. Confirmation: booking number 26, total price 4300 kr (2 nights × 2150 kr) | Room 80 was shown. "Bokning bekräftad! Bokningsnummer: 26, totalpris: 4300 kr" | ✔ |
| 2b | (control) The same room is not shown if the periods overlap by one night | Menu 3: Lund, 2026-12-17 to 2026-12-20, 1 guest | Room 80 is **not** shown | Room 80 was not shown (18 other rooms were shown) | ✔ |
| 3a | Overlapping bookings are rejected: the new period encloses an existing one | Menu 3: Lund, 2026-12-15 to 2026-12-29, 2 guests | Room 74 (booking 18, 17-27 Dec) is **not** shown | Room 74 was not shown (13 other rooms were shown) | ✔ |
| 3b | Overlapping bookings are rejected when the booking is saved (all overlap cases) | SQL: the "create booking" query in `databaseQueries.sql` for room 74 (booking 18, 17-27 Dec), see the periods below the table | `booked = 0` for all four overlapping periods, and `booked = 1` for the period that ends on the check-in day | `booked = 0` for all four overlapping periods, and `booked = 1` for the period 15-17 Dec (saved as booking 27) | ✔ |
| 4a | A too large group cannot book a room | Menu 3: Malmö, 2026-12-10 to 2026-12-12, 5 guests (no room holds more than 4) | "Inga lediga rum matchar sökningen." | "Inga lediga rum matchar sökningen." | ✔ |
| 4b | A too large group is rejected when the booking is saved | SQL: the "create booking" query with room 1 (holds 1 guest) and 2 guests | `booked = 0` | `booked = 0`, no booking was saved for room 1 | ✔ |
| 5a | Combined filters: pool + restaurant + max distance to city center | Menu 3: Lund, 2026-12-10 to 2026-12-12, 1 guest, pool = j, restaurant = j, max center 2000 m | Only Best Western Plus Hotel Planetstaden is shown, with rooms 76, 77, 78 and 79. Room 80 is booked (booking 11) and **not** shown | Only Best Western Plus Hotel Planetstaden was shown, with rooms 76, 77, 78 and 79 | ✔ |
| 5b | Combined filters: restaurant + max distance to beach | Menu 3: Malmö, 2026-12-10 to 2026-12-12, 1 guest, restaurant = j, max beach 2000 m | Only Clarion Hotel & Congress Malmö Live is shown (the only hotel with a restaurant within 2000 m from the beach) | Only Clarion Hotel & Congress Malmö Live was shown (13 rooms; room 5 is booked 6-14 Dec and was not shown) | ✔ |
| 5c | Combined filters that give no result | Menu 3: Lund, 2026-12-10 to 2026-12-12, 1 guest, pool = j, max center 300 m | "Inga lediga rum matchar sökningen." (the Lund hotels with a pool are 1500 m and 3200 m from the city center) | "Inga lediga rum matchar sökningen." | ✔ |
| 5d | Sorting by price (lowest first) | Menu 3: Malmö, 2026-12-10 to 2026-12-12, 2 guests, no filters, sort = n (price) | The column "Pris/natt" is in ascending order | "Pris/natt" was in ascending order, from 1350 to 2200 | ✔ |
| 5e | Sorting by rating (highest first) | Same search as 5d, sort = j (rating) | The column "Omdöme" is in descending order: 4.2 (Clarion) first and 3.8 (Comfort Hotel) last. Rooms with the same rating are sorted by price | "Omdöme" was in descending order: 4,2 (Clarion), 4,1 (Radisson), 4,0 (Best Western and Scandic) and 3,8 (Comfort Hotel) last. Within each rating, the rooms were sorted by price | ✔ |
| 5f | Sorting by rating, hotel without rating | Menu 3: Lund, 2026-12-10 to 2026-12-12, 2 guests, no filters, sort = j (rating) | Grand Hotel Lund (no rating, shown as "–") is shown last | Grand Hotel Lund (room 74, rating "–") was shown last | ✔ |
| 6a | Changing the number of guests within the room's capacity | Customer 4 selected. Menu 5: booking 1 (room 66, holds 2), new number of guests 2 | "Antal personer har ändrats." Menu 4 shows 2 guests for booking 1 | "Antal personer har ändrats." The booking list then showed 2 guests for booking 1 | ✔ |
| 6b | Changing the number of guests above the room's capacity | Customer 4 selected. Menu 5: booking 1, new number of guests 3 | "Ändringen kunde inte genomföras..." Menu 4 still shows 2 guests | "Ändringen kunde inte genomföras: bokningen finns inte för kunden, eller rummet är för litet." Booking 1 still had 2 guests | ✔ |
| 6c | Changing another customer's booking | Customer 4 selected. Menu 5: booking 2 (belongs to customer 1), new number of guests 1 | "Ändringen kunde inte genomföras..." | "Ändringen kunde inte genomföras: bokningen finns inte för kunden, eller rummet är för litet." | ✔ |
| 7 | A cancellation frees the room | Customer 8 selected. (1) Menu 3: same search as test 2, room 80 is **not** shown. (2) Menu 6: cancel booking 26. (3) Menu 3: the same search again | (1) Room 80 is not shown. (2) "Bokningen är avbokad." (3) Room 80 is shown again | (1) Room 80 was not shown. (2) Booking 26 was listed, then "Bokningen är avbokad." (3) Room 80 was shown again | ✔ |
| 8 | The data remains after the application has been restarted | Register a new customer (menu 1) and book a room for the customer (menu 3). Exit (menu 0) and start the program again with `dotnet run`. Choose the customer (menu 2) and show the bookings (menu 4) | The customer and the booking are still there | Customer "Test Kund" (id 13) was registered and booked room 29 (Scandic S:t Jörgen, 28 Dec - 1 Jan, booking 28, 6400 kr). After restarting the program, the customer was found by searching on the name, and booking 28 was shown | ✔ |

**Periods used in test 3b** (room 74 is booked 17-27 Dec by booking 18, customer 8 is used as `@customer_id`, 2 guests):

| Case | `@start_date` | `@end_date` | Expected | Actual |
|---|---|---|---|---|
| The new period overlaps the start of the existing booking | 2026-12-15 | 2026-12-18 | `booked = 0` | `booked = 0` |
| The new period overlaps the end of the existing booking | 2026-12-26 | 2026-12-29 | `booked = 0` | `booked = 0` |
| The new period encloses the existing booking | 2026-12-15 | 2026-12-29 | `booked = 0` | `booked = 0` |
| The new period is enclosed by the existing booking | 2026-12-20 | 2026-12-22 | `booked = 0` | `booked = 0` |
| The new period ends on the check-in day of the existing booking (no overlap) | 2026-12-15 | 2026-12-17 | `booked = 1` | `booked = 1` |

**Note:** The last case creates a new booking. Run `holidaymaker.sql` again after the SQL tests, or cancel the booking, if the database should be restored to the original test data.

## Input handling

In addition to the tests required by the assignment, the following tests were performed to verify that common input errors do not end the program.

| # | What is tested | How it was tested | Expected result | Actual result | Pass |
|---|---|---|---|---|---|
| 9a | Invalid menu choice | Enter `7`, `abc` and an empty line in the main menu | "Ogiltigt val, ange 0-6." and the menu is shown again | "Ogiltigt val, ange 0-6." three times, and the menu was shown again each time | ✔ |
| 9b | Letters instead of a number | Enter `två` as the number of guests | "Ange ett heltal, minst 1." and a new question | "Ange ett heltal, minst 1." and a new question | ✔ |
| 9c | Empty field | Leave the name empty when registering a customer | "Fältet får inte vara tomt." and a new question | "Fältet får inte vara tomt." and a new question | ✔ |
| 9d | Date outside the allowed period | Enter `2026-11-30` as check-in date | "Ange ett datum mellan 2026-12-01 och 2026-12-31." and a new question | "Ange ett datum mellan 2026-12-01 och 2026-12-31." and a new question | ✔ |
| 9e | Check-out before check-in | Check-in `2026-12-10`, check-out `2026-12-08` | "Utcheckning måste vara efter incheckning." and a new question | "Utcheckning måste vara efter incheckning." and a new question | ✔ |
| 9f | Email that is already registered | Register a new customer with the email `anna.karlsson@example.se` | "E-postadressen är redan registrerad." | "E-postadressen är redan registrerad." | ✔ |
| 9g | Booking without a selected customer | Start the program and choose menu 3 directly | "Välj en kund först (val 1 eller 2)." | "Välj en kund först (val 1 eller 2)." | ✔ |
| 9h | Room id that is not in the search result | Menu 3: any search with results, then enter a room id that is not in the list | "Rummet finns inte i sökresultatet." | "Rummet finns inte i sökresultatet." (room id 999) | ✔ |

## Summary

All 26 tests passed. No errors were found, and the program did not end unexpectedly in any of the tests.

**Observations** (not errors, but worth knowing):

1) The rating is shown with a decimal comma (e.g. `4,1`), since the program uses the computer's Swedish regional settings when numbers are printed
2) Rooms with the same price (or, when sorting by rating, the same rating and price) can be shown in a different order from one search to another, since the query does not specify any further sort order for them. This does not affect the requirements, which only concern price and rating
3) The new customer in test 8 got id 13 instead of 11. Inserts that are rejected by a constraint (e.g. the duplicate email in test 9f) still use up an AUTO_INCREMENT value in MySQL. Gaps in the id sequence are normal and do not affect the application
