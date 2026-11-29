# HabitManager

HabitManager ir ieradumu pārvaldnieks ar .NET MAUI lietotni un ASP.NET Core MVC tīmekļa vietni. Abi klienti ieradumu datus lasa un maina caur vienu ASP.NET Core Web API.

## Funkcionalitāte

- Apskatīt savu ieradumu sarakstu un katra ieraduma detaļas.
- Izveidot un rediģēt ieradumu, izvēloties izpildes biežumu: katru dienu vai noteiktās nedēļas dienās.
- Arhivēt ieradumu un atjaunot to no arhīva.
- Atzīmēt ieradumu kā izpildītu un redzēt, kuri ieradumi šodien jau ir izpildīti.
- Tīmekļa vietnē reģistrēt kontu ar segvārdu, e-pastu un paroli. Ar šo kontu var pieslēgties arī mobilajā lietotnē. Profila lapā redzams lietotāja segvārds un e-pasts.

## Risinājuma struktūra

| Projekts | Atbildība |
|---|---|
| `HabitManager.Domain` | Ieradumu modeļi un biznesa noteikumi. |
| `HabitManager.DataModels` | API pieprasījumu un atbilžu modeļi, ko izmanto abi klienti. |
| `HabitManager.Application` | Ieradumu pārvaldības darbības un datu glabātuves saskarne. |
| `HabitManager.Infrastructure` | Entity Framework Core datu piekļuve, ieradumu glabātuve un tās migrācijas. |
| `HabitManager.Api` | API kontrolieri, pieslēgtā lietotāja identificēšana un kļūdu apstrāde. |
| `HabitManager.Web` | ASP.NET Core MVC vietne, API klients, Identity kontu lapas un kontu datubāzes migrācijas. |
| `HabitManager.App` | .NET MAUI lietotne un API klients. |
| `HabitManager.TestData` | Testa datu ģenerēšana. |

## Nepieciešamā programmatūra

Instrukcija paredzēta Windows datoram.

- .NET 10 SDK, SQL Server un Entity Framework Core komandrindas rīks `dotnet-ef` (10. versija).
- JetBrains Rider vai Visual Studio. Mobilās lietotnes palaišanai nepieciešami arī .NET MAUI izstrādes rīki.
- Android pārbaudei: Android SDK Platform 36 un fizisks Android tālrunis vai emulators.

## Datubāzu sagatavošana

Projektā vienā SQL Server instancē izmanto divas datubāzes:

| Datubāze | Kas tajā glabājas | Kur atrodas migrācijas |
|---|---|---|
| Ieradumu datubāze (`HabitDbContext`) | Ieradumi, īpašnieka identifikators, izpildes grafiks, arhivēšanas statuss, izveides un labošanas laiks, kā arī izpildes ieraksti. | `HabitManager.Infrastructure/Persistence/Migrations` |
| Kontu datubāze (`HabitManagerIdentityDb`) | ASP.NET Core Identity konti, e-pasta adreses, segvārdi un autentifikācijai nepieciešamie dati. | `HabitManager.Web/Data/Migrations` |

Ieraduma īpašnieku nosaka pēc Identity konta identifikatora.

### 1. Pārbaudi savienojumus ar SQL Server

Pārliecinies, ka SQL Server darbojas. Ja datorā izmanto lokālo noklusējuma instanci, servera nosaukums ir `localhost`. Ja izmanto nosauktu instanci, norādi tās nosaukumu.

- `HabitManager.Api/appsettings.json` → `ConnectionStrings:HabitDatabase` norāda uz ieradumu datubāzi.
- `HabitManager.Web/appsettings.json` → `ConnectionStrings:DefaultConnection` norāda uz kontu datubāzi.
- API autentifikācijas konfigurācijai jānorāda uz to pašu `HabitManagerIdentityDb`, kuru izmanto Web projekts, lai ar tīmekļa vietnē reģistrētu kontu varētu pieslēgties arī telefonā.

### 2. Piemēro abu datubāzu migrācijas

Atver termināli **risinājuma mapē** — tajā, kurā atrodas `HabitManager.Api`, `HabitManager.Infrastructure` un `HabitManager.Web`. Vispirms sagatavo ieradumu datubāzi:

```powershell
dotnet ef database update --project HabitManager.Infrastructure --startup-project HabitManager.Api --context HabitDbContext
```

Pēc tam sagatavo lietotāju kontu datubāzi:

```powershell
dotnet ef database update --project HabitManager.Web --startup-project HabitManager.Web --context ApplicationDbContext
```

Ja datubāzes vēl nepastāv, komandas tās izveido, ja SQL Server lietotājam ir atbilstošas tiesības. Atkārtoti palaižot komandas, tiek piemērotas tikai trūkstošās migrācijas. Jaunas migrācijas projekta palaišanai nav jāveido.

## Lietotnes palaišana

1. Palaid `HabitManager.Api` ar palaišanas profilu `https` un atstāj to darboties. Projekta lokālā API adrese datorā ir `https://localhost:7248/`.
2. Palaid `HabitManager.Web` ar profilu `https` un pārlūkā atver **Web projekta** adresi, kas parādās palaišanas logā. Izvēlies **Register**, izveido kontu un pieslēdzies.
3. Lai pārbaudītu mobilo lietotni, Rider vai Visual Studio izvēlies `HabitManager.App`, norādi Android ierīci un palaid projektu. Tālrunim jāspēj sasniegt mobilajā API klientā konfigurēto HTTPS adresi. Bez portu pāradresācijas `localhost` telefonā apzīmē pašu telefonu, nevis izstrādes datoru.

## API galapunkti

Ieradumu un profila galapunkti izmanto pieslēgtā lietotāja kontu.

| Metode | Ceļš | Darbība |
|---|---|---|
| `GET` | `/api/profile/me` | Iegūt pieslēgtā lietotāja segvārdu. |
| `GET` | `/api/habits` | Iegūt savus ieradumus. |
| `GET` | `/api/habits/{id}` | Iegūt viena ieraduma detaļas. |
| `POST` | `/api/habits` | Izveidot ieradumu. |
| `PUT` | `/api/habits/{id}` | Rediģēt ieradumu. |
| `PUT` | `/api/habits/{id}/archive` | Arhivēt ieradumu. |
| `DELETE` | `/api/habits/{id}/archive` | Atjaunot ieradumu no arhīva. |
| `GET` | `/api/habits/{id}/completions` | Iegūt izpildes ierakstus. |
| `POST` | `/api/habits/{id}/completions` | Atzīmēt izpildi pieprasījumā norādītajā datumā. |
| `DELETE` | `/api/habits/{id}/completions/{date}` | Atcelt izpildes atzīmi norādītajā datumā. |

Datumu URL norāda formātā `yyyy-MM-dd`.

## Datu integritāte un kļūdas

- Datubāzes unikālais indekss nepieļauj divus izpildes ierakstus vienam ieradumam vienā datumā.
- Nederīgi ievaddati: HTTP `400`. Neeksistējošs ieradums: HTTP `404`. Mēģinājums atzīmēt arhivētu ieradumu kā izpildītu: HTTP `409`.
- Ja API nav sasniedzams vai darbība nav atļauta, lietotne parāda kļūdas paziņojumu.
- Dati saglabājas pēc API pārstartēšanas. Iepriekšējās versijas lokālie JSON dati netiek automātiski pārnesti uz SQL Server.

## Ierobežojumi

Abiem klientiem nepieciešams sasniedzams API. Mobilā lietotne bezsaistē neuzkrāj izmaiņas vēlākai sinhronizācijai. Ja API darbojas tikai izstrādes datorā, tālrunis nevarēs ielādēt ieradumus, kamēr dators būs izslēgts.
