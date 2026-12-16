# ERR · Essential Resource Redistribution
Module 1: User Management (register, email OTP, login, roles, password reset)

## Run
1. Open `appsettings.Development.json`: set the MySQL password. Leave `Smtp.Host` empty to print OTPs in the terminal while testing.
2. In this folder:
   ```
   dotnet restore
   dotnet tool install --global dotnet-ef
   dotnet ef migrations add InitialCreate
   dotnet run
   ```
   The `err` database and tables are created on first run.
3. Open the https URL shown in the terminal.

## Real OTP emails (Gmail)
Turn on 2-step verification, create an App Password, then set in `appsettings.Development.json`:
`"Smtp": { "Host": "smtp.gmail.com", "Port": 587, "User": "you@gmail.com", "Password": "<app password>", "From": "you@gmail.com" }`

## Admin login (development)
`admin@err.local` / `Admin@12345` (change in `SeedAdmin`).

## Replace the logo
Overwrite `wwwroot/images/logo.svg` (keep the file name). It updates the navbar and the centre of the hero.

## Notes
- `appsettings.Development.json` is git-ignored. Never commit passwords.
- Server version is set in `Program.cs` (MySQL 8.0.36). Change it if yours differs.
