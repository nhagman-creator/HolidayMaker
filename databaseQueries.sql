-- 1) CUSTOMERS:
-- A. READ all Customers
SELECT id, name, address, email, phone FROM customers ORDER BY id;

-- B. READ one Customer
-- workflow: set parameter value and insert (parameterized insertion) into query
SET @id    = 10;
SELECT id, name, address, email, phone FROM customers WHERE id = @id;

-- C. CREATE a new customer
-- workflow: Set parameter values and insert (parameterized insertion) into query
SET @name    = 'Emma Lindqvist';
SET @address = 'Södergatan 8, 211 34 Malmö, Sweden';
SET @email   = 'emma.lindqvist@example.se';
SET @phone   = '+46 70-174 06 16';

INSERT INTO customers (name, address, email, phone)
VALUES (@name, @address, @email, @phone);

-- 2) ROOMS:
-- A. Join hotels, rooms and amenities
SELECT
    *
FROM
    rooms                           AS r
INNER JOIN hotels                   AS h
    ON h.id = r.hotel_id
LEFT JOIN hotels_x_amenities        AS ha
    ON ha.hotel_id = h.id
LEFT JOIN amenities                 AS a
ON a.id = ha.amenity_id;

-- B. Create VIEW all with proper column names (Should be limited for for larger databases or if data need to be restricted)
-- i.e. apart from login credentials, a view could be created for each user groups with restricted access as an extra security measure
-- for this school assignment (beginners course in databases) no extra security measures regarding login, or limited data-access has been implemented
CREATE OR REPLACE VIEW view_all_rooms AS
SELECT
    h.name                                                      AS hotel,
    h.street                                                    AS street,
    h.postal                                                    AS postal_code,
    h.municipality                                              AS municipality,
    r.id                                                        AS room_id,
    r.room_number                                               AS room,
    r.max_occupants                                             AS capacity,
    r.price                                                     AS price,
    GROUP_CONCAT(a.amenity ORDER BY a.amenity SEPARATOR ', ')   AS amenities,
    h.dist_to_beach_m                                           AS beach_m,
    h.dist_to_city_center_m                                     AS city_center_m,
    h.rating                                                    AS rating
FROM
    rooms                       AS r
INNER JOIN hotels               AS h
ON h.id = r.hotel_id
LEFT JOIN hotels_x_amenities    AS ha
ON ha.hotel_id = h.id
LEFT JOIN amenities             AS a
ON a.id = ha.amenity_id
GROUP BY r.id;

-- C. Parameterized queries to avoid sql-injection, to search for municipality, check-in and check-out date, and number of guests
SET @municipality  = 'Malmö';
SET @start_date    = '2026-12-10';
SET @end_date      = '2026-12-17';
SET @max_occupants = 2;

SELECT r.hotel, r.municipality, r.room_id, r.room, r.capacity, r.price
FROM view_all_rooms AS r
WHERE r.municipality = @municipality
AND r.capacity    >= @max_occupants
AND NOT EXISTS (
    SELECT 1
    FROM bookings AS b
    INNER JOIN booking_statuses AS s ON s.id = b.status_id
    WHERE b.room_id    = r.room_id
    AND s.status <> 'cancelled'
    AND b.start_date < @end_date      -- existing booking starts before the new stay ends
    AND b.end_date   > @start_date    -- and ends after the new stay starts
    )
ORDER BY r.price;

-- D Add filter to query (I) pool (II) Restaurant (III) max dist beach (IV) max dist city-center
-- TO BE DONE
use the same view -
    For filters (i.e. pool exist)
    add "set @paramter" in WHERE @parameter = true && pool = pool
same logic for other filters
same logic for group by..

-- 3) BOOKING:
-- A. Join bookings, hotels, rooms and booking_statuses
CREATE OR REPLACE VIEW view_customer_bookings AS
SELECT
    b.booking_number        AS Booking_number,
    c.id                    AS Customer_id,
    c.name                  AS Customer,
    h.name                  AS Hotel,
    r.id                    AS Room_id,
    r.room_number           AS Room,
    b.start_date            AS Check_in,
    b.end_date              AS Check_out,
    b.status_id             AS Status,
    b.number_of_occupants   AS Persons,
    r.price                 AS Price_per_night,
    DATEDIFF(b.end_date, b.start_date) * r.price   AS Total
FROM bookings AS b
INNER JOIN customers    AS c ON c.id = customer_id
INNER JOIN rooms        AS r ON r.id = b.room_id
INNER JOIN hotels       AS h ON h.id = r.hotel_id;

-- B. Show all bookings for one customer
SET @id = 11;
SELECT
    cb.Booking_number,
    cb.Hotel,
    cb.Room,
    cb.Check_in,
    cb.Check_out,
    cb.Persons,
    cb.Total
FROM view_customer_bookings AS cb
WHERE Customer_id = @id;

-- B. Create booking
SET @customer_id    = 11;
SET @occupants      = 2;
SET @room_id        = 54;
SET @start_date     = '2026-12-10';
SET @end_date       = '2026-12-17';
SET @status_id      = 1;
INSERT INTO bookings (customer_id, number_of_occupants, room_id, start_date, end_date, status_id, total_price)
SELECT
    @customer_id,
    @occupants,
    @room_id,
    @start_date,
    @end_date,
    @status_id,
    DATEDIFF(@end_date, @start_date) * r.price
FROM
    rooms AS r
WHERE r.id = @room_id;

-- 4 Change number of guests in a booking
SET @booking_number = 26;
SET @new_occupants = 3;

UPDATE bookings
SET
    number_of_occupants = @new_occupants
WHERE
    booking_number = @booking_number;

-- 5 Cancel booking
SET @booking_number = 26;
SET @new_status = 4;

UPDATE bookings
SET
    status_id = @new_status
WHERE
    booking_number = @booking_number;