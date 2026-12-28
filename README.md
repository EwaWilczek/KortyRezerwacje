# 🎾 Korty Rezerwacje

Aplikacja webowa do rezerwacji kortów tenisowych, zbudowana w oparciu o wzorzec **MVC** w **ASP.NET Core**.
Projekt zaliczeniowy z przedmiotu **Technologie Webowe**.

## Funkcje

### Użytkownik
- rejestracja i logowanie (ASP.NET Core Identity)
- przeglądanie kortów (opis, nawierzchnia, cena za godzinę)
- wybór dnia i wolnej godziny – terminy ładowane dynamicznie (AJAX / `fetch`)
- formularz rezerwacji z walidacją (telefon, liczba graczy, uwagi)
- „Moje rezerwacje” – podgląd, edycja (zmiana godziny / danych) i anulowanie

### Administrator (panel `/Admin`)
- **Dashboard** – rezerwacje do zatwierdzenia, aktywne, dzisiejsze, wolne terminy, przychód, obłożenie kortów
- **Rezerwacje** – lista z filtrem statusu, zatwierdzanie / odrzucanie
- **Korty** – dodawanie, edycja, usuwanie (CRUD)
- **Terminy** – przegląd dzień po dniu, generator terminów (zakres dni, godziny otwarcia, długość gry)

## Technologie

| Obszar | Wykorzystanie |
|---|---|
| ASP.NET Core MVC (.NET 10) | kontrolery, routing, widoki Razor, Area `Admin` |
| Entity Framework Core + SQLite | model relacyjny, migracje, seed danych |
| ASP.NET Core Identity | logowanie, rejestracja, role `Admin` / `User` |
| Bootstrap 5 + własny CSS | layout, motyw „kort tenisowy” |
| JavaScript | walidacja (jQuery Validation), modale, podgląd generatora, AJAX `fetch` |

## Uruchomienie

Wymagane: [.NET SDK 10](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/EwaWilczek/KortyRezerwacje.git
cd KortyRezerwacje
dotnet run
```

Aplikacja będzie dostępna pod adresem wyświetlonym w terminalu (np. `http://localhost:5062`).
Baza danych SQLite (`app.db`) tworzy się automatycznie przy pierwszym uruchomieniu – migracje i dane startowe
(4 korty, terminy na 7 dni, konta testowe) wykonują się same.

## Konta testowe

| Rola | Login | Hasło |
|---|---|---|
| Administrator | `admin@korty.pl` | `Admin123!` |
| Użytkownik | `jan@korty.pl` | `User123!` |

Każde nowo zarejestrowane konto otrzymuje automatycznie rolę `User`.

## Model danych

```mermaid
erDiagram
    AspNetUsers ||--o{ Reservations : "składa"
    Services ||--o{ TimeSlots : "ma"
    TimeSlots ||--o{ Reservations : "dotyczy"

    AspNetUsers {
        string Id PK
        string Email
        string PasswordHash
    }
    Services {
        int Id PK
        string Name
        string Description
        decimal Price
    }
    TimeSlots {
        int Id PK
        int ServiceId FK
        datetime Start
        datetime End
    }
    Reservations {
        int Id PK
        int TimeSlotId FK
        string UserId FK
        string PhoneNumber
        int PlayersCount
        string Notes
        int Status
        datetime CreatedAt
    }
```

Status rezerwacji: `0 – Oczekuje`, `1 – Zatwierdzona`, `2 – Odrzucona`, `3 – Anulowana`.

## Struktura projektu

```
Areas/Admin/        panel administratora (kontrolery + widoki)
Areas/Identity/     logowanie i rejestracja (Identity)
Controllers/        kontrolery części użytkownika
Data/               DbContext, migracje, seed, AppUserManager
Models/             encje i view modele
Views/              widoki Razor, layout, partiale
wwwroot/            CSS, JavaScript, biblioteki
```
