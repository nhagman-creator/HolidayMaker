# Holiday Maker - E/R diagram

The diagram shows all tables in the database `HolidayMaker`, with their columns, data types, primary keys (PK), foreign keys (FK), unique keys (UK) and relationships. Constraints that cannot be shown with the key markers (NOT NULL, CHECK) are written as comments next to each column.

```mermaid
erDiagram
    customers {
        INT_UNSIGNED id PK "AUTO_INCREMENT"
        VARCHAR_100 name "NOT NULL, CHECK not empty"
        VARCHAR_255 address "NOT NULL"
        VARCHAR_255 email UK "NOT NULL, CHECK not empty"
        VARCHAR_20 phone "NOT NULL, CHECK not empty"
    }

    hotels {
        INT_UNSIGNED id PK "AUTO_INCREMENT"
        VARCHAR_100 name "NOT NULL"
        VARCHAR_150 street "NOT NULL"
        VARCHAR_50 postal "NOT NULL"
        VARCHAR_100 municipality "NOT NULL"
        MEDIUMINT_UNSIGNED dist_to_beach_m "NOT NULL, meters"
        MEDIUMINT_UNSIGNED dist_to_city_center_m "NOT NULL, meters"
        DECIMAL_2_1 rating "NULL = no rating yet, CHECK 1-5"
    }

    rooms {
        SMALLINT_UNSIGNED id PK "AUTO_INCREMENT"
        INT_UNSIGNED hotel_id FK "NOT NULL, UK together with room_number"
        VARCHAR_10 room_number "NOT NULL, UK together with hotel_id"
        TINYINT_UNSIGNED max_occupants "NOT NULL, CHECK > 0"
        DECIMAL_10_2 price "NOT NULL, per night, CHECK >= 0"
    }

    amenities {
        SMALLINT_UNSIGNED id PK "AUTO_INCREMENT"
        VARCHAR_100 amenity UK "NOT NULL, Pool or Restaurant"
    }

    hotels_x_amenities {
        INT_UNSIGNED hotel_id PK, FK "composite PK"
        SMALLINT_UNSIGNED amenity_id PK, FK "composite PK"
    }

    bookings {
        BIGINT_UNSIGNED booking_number PK "AUTO_INCREMENT"
        INT_UNSIGNED customer_id FK "NOT NULL"
        SMALLINT_UNSIGNED room_id FK "NOT NULL"
        DATE start_date "NOT NULL, CHECK start_date < end_date"
        DATE end_date "NOT NULL, CHECK period 2026-12-01 to 2027-01-01"
        TINYINT_UNSIGNED number_of_occupants "NOT NULL, CHECK > 0"
    }

    hotels    ||--o{ rooms              : "has"
    customers ||--o{ bookings           : "makes"
    rooms     ||--o{ bookings           : "is booked in"
    hotels    ||--o{ hotels_x_amenities : "has"
    amenities ||--o{ hotels_x_amenities : "exists at"
```

## Relationships

**hotels - rooms (one-to-many)** - A hotel has zero or more rooms, and each room belongs to exactly one hotel (`rooms.hotel_id`). A room number is unique within its hotel, but the same room number (e.g. `'001'`) can exist at several hotels.

**customers - bookings (one-to-many)** - A customer can have zero or more bookings, and each booking belongs to exactly one customer (`bookings.customer_id`).

**rooms - bookings (one-to-many)** - A room can be booked zero or more times (for different periods), and each booking is for exactly one room (`bookings.room_id`).

**hotels - amenities (many-to-many, via hotels_x_amenities)** - A hotel can have several amenities, and an amenity can exist at several hotels. The linking table `hotels_x_amenities` stores one row per combination, with the composite primary key (`hotel_id`, `amenity_id`) so that the same combination can only be stored once.

## Notes

1) The total price of a booking is not stored. It is calculated as number of nights × `rooms.price` (to avoid storing the same information twice)
2) That a booking's number of guests fits in the room (`number_of_occupants <= rooms.max_occupants`), and that a room is not double-booked, cannot be enforced with CHECK constraints, since they involve values from other rows and tables. These rules are therefore checked in the SQL statements that create and change bookings
3) The two views (`view_all_rooms` and `view_customer_bookings`) are not shown in the diagram, since they do not store any data of their own. They are created in `holidaymaker.sql` (PART III)
4) In Mermaid, the data types are written with underscores instead of spaces and parentheses, e.g. `VARCHAR_100` means `VARCHAR(100)` and `DECIMAL_10_2` means `DECIMAL(10, 2)`
