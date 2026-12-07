# Leltározó alkalmazás

Kliens–szerver alapú rendszer egyetemi eszközök leltározására. Az eszközök
Excelből importálhatók, a leltározók vonalkód vagy leltárszám alapján
rögzítik a talált eszközöket, a rendszer pedig kimutatja a hiányokat és a
többleteket, és a lezárt leltárakat össze is tudja hasonlítani.

**Technológiák:** ASP.NET Core 9 Web API, SignalR, EF Core + PostgreSQL, .NET MAUI

Projekt Labor (VEMIINB336PL), 3. csoport: Németh Márton, Horváth Kristóf, Kelemen Ákos

## Előfeltételek

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022 a *.NET MAUI* és az *ASP.NET* munkaterheléssel

## Letöltés

```
git clone https://github.com/Akos31/projektlab_leltar.git
cd projektlab_leltar/InventoryApp/InventoryApp
```

## Beállítás

Az adatbázis elérését és a JWT kulcsot user-secretsben kell megadni:

```
dotnet user-secrets set "ConnectionStrings:Default" "<PostgreSQL connection string>"
dotnet user-secrets set "Jwt:Key" "<legalább 32 karakteres kulcs>"
dotnet dev-certs https --trust
```

## Futtatás

1. Nyisd meg az `InventoryApp/InventoryApp.slnx` fájlt Visual Studióban.
2. A Solutionön jobb klikk, majd **Configure Startup Projects** → **Multiple startup projects**.
   Itt az `InventoryApp` és az `InventoryApp.Client` legyen **Start**.
3. A kliens futtatási célja legyen **Windows Machine**, majd indítás: **F5**.

Az adatbázis induláskor automatikusan létrejön. A szerver a `https://localhost:7080` címen fut,
Swagger: `https://localhost:7080/swagger`.
