# Truck Visit API

REST API built in C#/.NET 10 to manage truck visits at a DFDS terminal.

- Trucks visits move through four stages: Pre-Registered, At Gate, On Site and Completed
- Each visit is stored with truck, driver and activity information
- Data is stored in a SQLite database for simplicity
- All API endpoints are protected by an API key. 
- Invalid keys return 401 Unauthorized and requests are limited to 100 per minute any over returns 429 Too Many Requests.

## Running the Application

- Run the solution and open Swagger at https://localhost:5001/swagger/index.html 
- The SQLite database visits.db is created when it is first run
- To authenticate, click 'Authorize' in Swagger and enter the ApiKey: TruckVisitApiKey
- The key is stored in appsettings.json and saved for the session

## API Endpoints

POST /api/visits
- Registers a new truck when it arrives with all details required to manage the shipment

GET /api/visits
- Returns all stored truck visits with all data, this is in time order of when it arrived at the terminal with the most recent first

PATCH /api/visits/{id}/status
- Updates the status of an exisiting visit. 
- The ID is used to get the correct shipment. 
- Statuses must be updated one stage at a time. Visits can move forwards or backwards between the adjacent stages
- PreRegistered <-> AtGate <-> OnSite <-> Completed

## Data

Visit
- Id
- Status (PreRegistered / AtGate / OnSite / Completed)
- TruckLicensePlate
- CreatedTime / CreatedBy
- UpdatedTime / UpdatedBy

Driver
  - Id
  - FirstName
  - LastName

Activity
  - Id
  - Type — Delivery / Collection
  - UnitNumber (e.g. 'DFDS12345')
