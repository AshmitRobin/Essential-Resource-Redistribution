# ERR · Essential Resource Redistribution
Module 1 (User Management) + Module 8 (Admin Management)

## Set up (existing project)
1. Put this `ERR` folder where you work. From your OLD ERR folder copy into it:
   - the `Migrations` folder (it holds `InitialCreate`, which Railway already has)
   - `appsettings.Development.json` (your Railway connection string and SMTP)
2. Connect with a VPN or phone hotspot (college WiFi blocks the Railway port).
3. In this folder run:
   ```
   dotnet ef migrations add AddAdminModule
   dotnet run
   ```
   `dotnet run` applies the migration to the shared database.
4. Commit the new files in `Migrations` to GitHub so teammates get them.

## What the migration adds
- `AspNetUsers.CreatedAt`
- Tables `Categories` (seeded: Clothes, Books, Furniture, Bedding, Stationery, Electronics), `Resources`, `Requests`, `Distributions`

## Admin
Log in with the seeded admin (`SeedAdmin` in appsettings). Admin pages: Dashboard, Users, Listings, Categories, Records (Requests and Distributions).

## Notes for the team
- Everyone must use the entity classes in `Models/Domain.cs`. Do not create another `Resource`, `Request`, `Category` or `Distribution` class.
- Listing, request and distribution modules must treat `Resource.Status == "Removed"` as hidden.
- Never commit `appsettings.Development.json`.
