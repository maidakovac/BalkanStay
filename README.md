# BalkanStay

**BalkanStay** je web aplikacija za pretragu i rezervaciju apartmana na području Balkana.

Tehnologije:
- **Backend**: .NET 8 Web API
- **Frontend**: Angular

## Projektna struktura

Repozitorij je organizovan u dvije glavne cjeline:

- `backend/` - .NET rješenje i API projekti
- `frontend/RS1_2024_25_angular_template/` - Angular aplikacija

## Pokretanje aplikacije

### Backend

Potrebno:
- Visual Studio 2022 ili noviji, ili `.NET SDK 8.0+`
- SQL Server

Pokretanje:

1. Otvorite `backend/BalkanStayBackend.sln`.
2. Postavite `RS1_2024_25.API` kao startup project.
3. Pokrenite migracije baze podataka.
4. Pokrenite API.

Primjer kroz CLI:

```bash
cd backend/RS1_2024_25.API
dotnet restore
dotnet ef database update
dotnet run
```

### Frontend

Frontend se pokreće iz Angular projekta:

```bash
cd frontend/RS1_2024_25_angular_template
npm install
npm start
```

Angular aplikacija će se podrazumijevano pokrenuti na `http://localhost:4200`.

## Testni nalozi

Testni nalozi se kreiraju automatski prilikom prvog pokretanja migracija.

| Uloga | Username | Email | Lozinka |
| --- | --- | --- | --- |
| Administrator | `adilAdmin` | - | `password` |
| Korisnik | `adilUser` | `adil+1@edu.fit.ba` | `password` |

## Autor

- Ime i prezime: Izel Repuh
- Godina studija: 3. godina
- Predmet: RS1 - Razvoj softvera 1
