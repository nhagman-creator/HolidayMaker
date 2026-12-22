-- 1) CUSTOMERS:
-- A. READ all Customers
-- (flow 1A)
SELECT id, name, address, email, phone
FROM customers
ORDER BY id;

-- B. Search for a customer by name
-- workflow: set parameter value and insert (parameterized insertion) into query
SET @search = '%karl%';

SELECT id, name, address, email, phone
FROM customers
WHERE name LIKE @search
ORDER BY name;

-- C. Search for a customer by id
SET @id = 8;

SELECT id, name, address, email, phone
FROM customers
WHERE id = @id;

-- D. CREATE a new customer
-- workflow: Set parameter values and insert (parameterized insertion) into query
-- (flow 1B)
SET @name = 'Emma Lindqvist';

SET @address = 'Södergatan 8, 211 34 Malmö, Sweden';

SET @email = 'emma.lindqvist@example.se';

SET @phone = '+46 70-174 06 16';

INSERT INTO customers (name, address, email, phone)
VALUES (@name,
        @address,
        @email,
        @phone);

SELECT LAST_INSERT_ID() AS new_customer_id;

-- 2) ROOMS:
-- A. View-preparation: join hotels, rooms and amenities
SELECT *
FROM rooms AS r
         INNER JOIN hotels AS h ON h.id = r.hotel_id
         LEFT JOIN hotels_x_amenities AS ha ON ha.hotel_id = h.id
         LEFT JOIN amenities AS a ON a.id = ha.amenity_id;

-- B. VIEW view_all_rooms (rooms with hotel, amenities, distances and rating)
-- The view is created in holidaymaker.sql (PART III)

-- C. Parameterized queries to avoid sql-injection, to search for municipality, check-in and check-out date, and number of guests
SET @municipality = 'Malmö';

SET @start_date = '2026-12-10';

SET @end_date = '2026-12-17';

SET @guests = 2;

SELECT r.hotel, r.municipality, r.room_id, r.room, r.capacity, r.price
FROM view_all_rooms AS r
WHERE r.municipality = @municipality
  AND r.capacity >= @guests
  AND NOT EXISTS (SELECT 1
                  FROM bookings AS b
                  WHERE b.room_id = r.room_id
                    AND b.start_date < @end_date -- existing booking starts before the new stay ends
                    AND b.end_date > @start_date -- and ends after the new stay starts
)
ORDER BY r.price;

-- D Add filter to query (I) pool (II) Restaurant (III) max dist beach (IV) max dist city-center
-- (Flow 2)
SET @need_pool = 0;
-- 1 = must have a pool, 0 = not necessary
SET @need_restaurant = 1;
-- 1 = must have a restaurant, 0 = not necessary
SET @max_beach_m = NULL;
-- NULL = don't care
SET @max_center_m = 1000;
-- NULL = don't care
SET @sort = 'rating';
-- 'price' = cheapest first, 'rating' = highest rating first

SELECT r.hotel, r.municipality, r.room_id, r.room, r.capacity, r.price, r.rating
FROM view_all_rooms AS r
WHERE @start_date < @end_date -- filter away reversed or equal dates
  AND r.municipality = @municipality
  AND r.capacity >= @guests
  AND NOT EXISTS (SELECT 1
                  FROM bookings AS b
                  WHERE b.room_id = r.room_id
                    AND b.start_date < @end_date
                    AND b.end_date > @start_date)
  AND (
    @need_pool = 0
        OR r.has_pool = 1
    )
  AND (
    @need_restaurant = 0
        OR r.has_restaurant = 1
    )
  AND (
    @max_beach_m IS NULL
        OR r.beach_m <= @max_beach_m
    )
  AND (
    @max_center_m IS NULL
        OR r.city_center_m <= @max_center_m
    )
ORDER BY CASE
             WHEN @sort = 'price' THEN r.price
             END ASC,
         CASE
             WHEN @sort = 'rating' THEN r.rating
             END DESC,
         r.price ASC;

-- 3) BOOKING:
-- A. VIEW view_customer_bookings (bookings joined with customers, rooms and hotels, total price = nights * price per night)
-- The view is created in holidaymaker.sql (PART III)

-- B. Show all bookings for one specific customer
-- (flow 4A)
-- SET @id = 11;

-- Better test case than 11 (customer nr 8 has more bookings)
SET @id = 8;

SELECT cb.Booking_number, cb.Hotel, cb.Room, cb.Check_in, cb.Check_out, cb.Persons, cb.Total
FROM view_customer_bookings AS cb
WHERE Customer_id = @id
ORDER BY cb.Check_in;

-- C. Total sum of all bookings made by one specific customer
-- (flow 4B)
SELECT SUM(Total) AS Total_all_bookings
FROM view_customer_bookings
WHERE @id = Customer_id;

-- D. Create booking
-- (flow 3A)
SET @customer_id = 8;

SET @occupants = 2;

SET @room_id = 54;

SET @start_date = '2026-12-10';

SET @end_date = '2026-12-17';

INSERT INTO bookings (customer_id,
                      number_of_occupants,
                      room_id,
                      start_date,
                      end_date)
SELECT @customer_id,
       @occupants,
       r.id,
       @start_date,
       @end_date
FROM rooms AS r
WHERE @room_id = r.id
  AND @occupants <= r.max_occupants -- condition 1: group fits in room
  AND NOT EXISTS ( -- condition 2: no overlapping bookings for this room
    SELECT 1
    FROM bookings AS b
    WHERE @room_id = b.room_id
      AND @end_date > b.start_date
      AND @start_date < b.end_date);

SELECT ROW_COUNT() AS booked;
-- only for testing, not needed in C# as ExecuteNonQueryAsync() does the same

-- D. Confirmation: booking number and total price of the new booking
-- (flow 3B)
SELECT Booking_number, Total
FROM view_customer_bookings
WHERE Booking_number = LAST_INSERT_ID();

-- 5 Change number of guests in a booking
SET @booking_number = 1;

SET @customer_id = 4; -- booking 1 belongs to customer 4

SET @new_occupants = 2;

UPDATE bookings AS b
    INNER JOIN rooms AS r ON r.id = b.room_id
SET b.number_of_occupants = @new_occupants
WHERE @booking_number = b.booking_number
  AND b.customer_id = @customer_id -- only the selected customer's own bookings can be changed
  AND @new_occupants <= r.max_occupants;
-- constraint: number of occupants must fit in the booked room

SELECT ROW_COUNT() AS updated;
-- for testing, C# ExecuteNonQueryAsync() does this

-- 6 Cancel booking (removes the booking, the room becomes available again)
SET @booking_number = 26;

SET @customer_id = 8; -- booking 26 is created for customer 8 by the "create booking" test above

DELETE
FROM bookings
WHERE booking_number = @booking_number
  AND customer_id = @customer_id; -- only the selected customer's own bookings can be cancelled

SELECT ROW_COUNT() AS cancelled;
-- for testing, 1 = booking removed, 0 = no booking with that number for this customer