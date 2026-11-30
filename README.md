# HabitManager

HabitManager ir ieradumu pārvaldnieks ar .NET MAUI mobilo lietotni un ASP.NET Core MVC tīmekļa vietni. Abi klienti izmanto vienu ASP.NET Core Web API un kopīgu servera datubāzi.

Mobilā lietotne papildus izmanto lokālo SQLite datubāzi, kas ļauj pārvaldīt ieradumus arī bez savienojuma ar API.

Izmantojot vienu lietotāja kontu abās lietotnēs, iespējams piekļūt saviem ieradumiem gan telefonā, gan tīmekļa pārlūkprogrammā. Mobilajā lietotnē datu sinhronizācija ar serveri notiek automātiski, kad API ir sasniedzams.

## Funkcionalitāte

### Kopīgā funkcionalitāte

- Lietotāja autentifikācija.
- Aktīvo ieradumu saraksta apskatīšana.
- Ieraduma detaļu apskatīšana.
- Ieraduma izveidošana un rediģēšana.
- Ieraduma nosaukuma un apraksta norādīšana.
- Izpildes grafika konfigurēšana — katru dienu vai noteiktās nedēļas dienās.
- Ieraduma izpildes atzīmēšana.
- Ieraduma izpildes atzīmes noņemšana.
- Ieraduma arhivēšana.
- Arhivēto ieradumu saraksta apskatīšana.
- Ieraduma atjaunošana no arhīva.
- Lietotāja datu nodalīšana no citu lietotāju datiem.

## Risinājuma struktūra

| Projekts | Atbildība |
|---|---|
| `HabitManager.Domain` | Domēna modeļi, ieradumu biznesa loģika un validācija. |
| `HabitManager.DataModels` | DTO modeļi un API pieprasījumu un atbilžu struktūras. |
| `HabitManager.Application` | Lietojumprogrammas biznesa darbības un datu glabātuvju saskarnes. |
| `HabitManager.Infrastructure` | Datu piekļuve, Entity Framework Core konfigurācija un datubāzes migrācijas. |
| `HabitManager.Api` | REST API, autentifikācija un ieradumu pārvaldības galapunkti. |
| `HabitManager.Web` | ASP.NET Core MVC tīmekļa vietne un API klients. |
| `HabitManager.App` | .NET MAUI mobilā lietotne, lokālā datubāze un sinhronizācija. |
| `HabitManager.TestData` | Testa datu ģenerēšana. |

## Datubāzes

### Ieradumu datubāze

Microsoft SQL Server datubāzē tiek glabāti:

- Ieradumu identifikatori.
- Ieradumu īpašnieku identifikatori.
- Ieradumu nosaukumi un apraksti.
- Izpildes grafiki.
- Arhivēšanas statuss.
- Ieradumu izveidošanas un rediģēšanas laiks.
- Ieradumu izpildes ieraksti.
- Mobilās sinhronizācijas pieprasījumu apstrādes ieraksti.

### Lietotāju kontu datubāze

Lietotāju kontu pārvaldīšanai tiek izmantots ASP.NET Core Identity.

Datubāzē tiek glabāti:

- Lietotāju identifikatori.
- E-pasta adreses.
- Segvārdi.
- Paroļu jaucējvērtības.
- Autentifikācijai nepieciešamie dati.

### Savienojumu pārbaude ar SQL Server

Pārliecinies, ka SQL Server darbojas. Ja datorā izmanto lokālo noklusējuma instanci, servera nosaukums ir `localhost`. Ja izmanto nosauktu instanci, norādi tās nosaukumu.

- `HabitManager.Api/appsettings.json` → `ConnectionStrings:HabitDatabase` norāda uz ieradumu datubāzi.
- `HabitManager.Web/appsettings.json` → `ConnectionStrings:DefaultConnection` norāda uz kontu datubāzi.
- API autentifikācijas konfigurācijai jānorāda uz to pašu `HabitManagerIdentityDb`, kuru izmanto Web projekts, lai ar tīmekļa vietnē reģistrētu kontu varētu pieslēgties arī telefonā.

### Migrācijas

Terminālī, atrodoties risinājuma saknes mapē, izpildi ieradumu datubāzes migrācijas:

```powershell
dotnet ef database update --project HabitManager.Infrastructure --startup-project HabitManager.Api --context HabitDbContext
```

Pēc tam izpildi lietotāju kontu datubāzes migrācijas:

```powershell
dotnet ef database update --project HabitManager.Web --startup-project HabitManager.Web --context ApplicationDbContext
```

Ja datubāzes vēl nepastāv, komandas tās izveido, ja SQL Server lietotājam ir atbilstošas tiesības. Atkārtoti palaižot komandas, tiek piemērotas tikai trūkstošās migrācijas. Jaunas migrācijas projekta palaišanai nav jāveido.

### Lokālā SQLite datubāze

Mobilajā lietotnē lokāli tiek glabāti:

- Lietotāja ieradumi.
- Ieradumu izpildes grafiki.
- Ieradumu izpildes ieraksti.
- Arhivētie ieradumi.
- Gaidošās sinhronizācijas izmaiņas.

Lokālā datu glabāšana nodrošina iespēju turpināt darbu arī tad, ja API nav sasniedzams.

Lokālie dati tiek nodalīti atbilstoši lietotāja kontam.

## Autentifikācija

Lietotāju autentifikācijai tiek izmantots ASP.NET Core Identity.

Lietotājs var reģistrēties tīmekļa vietnē, norādot:

- Segvārdu.
- E-pasta adresi.
- Paroli.

Pēc reģistrācijas lietotājs var izmantot vienu kontu gan tīmekļa vietnē, gan mobilajā lietotnē.

API autentificētajiem pieprasījumiem tiek izmantots Bearer Token.

Mobilajā lietotnē autentifikācijas informācija tiek saglabāta, izmantojot SecureStorage, lai lietotājs pēc iepriekšējas veiksmīgas autentifikācijas varētu atkārtoti atvērt lietotni arī bez savienojuma ar API.

## Bezsaistes režīms

Bezsaistes režīms ir realizēts .NET MAUI mobilajā lietotnē.

Ja API nav sasniedzams, lietotājs var:

- Apskatīt lokāli saglabātos ieradumus.
- Izveidot jaunus ieradumus.
- Rediģēt esošos ieradumus.
- Atzīmēt ieraduma izpildi.
- Noņemt ieraduma izpildes atzīmi.
- Arhivēt ieradumus.
- Atjaunot ieradumus no arhīva.

Visas izmaiņas tiek saglabātas lokālajā SQLite datubāzē.

Bezsaistē veiktās izmaiņas netiek zaudētas pēc lietotnes aizvēršanas vai atkārtotas palaišanas.

Pirmajai autentifikācijai nepieciešams savienojums ar API.

ASP.NET Core MVC tīmekļa vietnē bezsaistes režīms nav realizēts.

## Datu sinhronizācija

Mobilajā lietotnē tiek izmantota automātiska divvirzienu datu sinhronizācija.

Sinhronizācijas process:

1. Lietotājs veic izmaiņas mobilajā lietotnē.
2. Izmaiņas tiek saglabātas lokālajā SQLite datubāzē.
3. Izmaiņas tiek reģistrētas gaidošo darbību sarakstā.
4. Mobilā lietotne pārbauda API pieejamību.
5. Ja API ir sasniedzams, gaidošās izmaiņas tiek nosūtītas uz serveri.
6. Pēc veiksmīgas apstrādes sinhronizētās darbības tiek noņemtas no gaidošo darbību saraksta.
7. Mobilā lietotne saņem aktuālos servera datus.
8. Lokālie dati un lietotāja saskarne tiek atjaunoti.

Sinhronizācija tiek veikta automātiski, neprasot lietotājam manuāli atjaunot ieradumu sarakstu mobilajā lietotnē.

Tīmekļa vietnē aktuālie servera dati tiek iegūti, atverot vai pārlādējot attiecīgo lapu.

### Atkārtotu pieprasījumu apstrāde

Serverī tiek izmantoti `MobileReceipt` ieraksti, lai identificētu jau apstrādātos mobilās sinhronizācijas pieprasījumus.

Tas samazina risku, ka viena darbība tiks izpildīta atkārtoti, piemēram, ja savienojums tiek pārtraukts pēc servera veiktas darbības, bet pirms mobilā lietotne saņem atbildi.

### Sinhronizācijas statuss

Mobilajā lietotnē tiek attēlots sinhronizācijas statuss un gaidošo izmaiņu skaits.

Statusu piemēri:

- `Up to date` — lokālie dati ir sinhronizēti ar serveri.
- `Server unavailable` — API pašlaik nav sasniedzams.
- `Pending changes` — vēl nesinhronizēto izmaiņu skaits.

## API galapunkti

| HTTP metode | Galapunkts | Apraksts |
|---|---|---|
| POST | `/api/auth/login?useCookies=false` | Lietotāja autentifikācija un piekļuves marķiera saņemšana. |
| GET | `/api/profile/me` | Autentificētā lietotāja profila iegūšana. |
| GET | `/api/habits` | Lietotāja ieradumu saraksta iegūšana. |
| GET | `/api/habits/{id}` | Ieraduma detaļu iegūšana. |
| POST | `/api/habits` | Jauna ieraduma izveidošana. |
| PUT | `/api/habits/{id}` | Ieraduma rediģēšana. |
| PUT | `/api/habits/{id}/archive` | Ieraduma arhivēšana. |
| DELETE | `/api/habits/{id}/archive` | Ieraduma atjaunošana no arhīva. |
| GET | `/api/habits/{id}/completions` | Ieraduma izpildes ierakstu iegūšana. |
| POST | `/api/habits/{id}/completions` | Ieraduma izpildes atzīmēšana. |
| DELETE | `/api/habits/{id}/completions/{date}` | Ieraduma izpildes atzīmes noņemšana. |

Datumi API pieprasījumu URL tiek norādīti formātā `yyyy-MM-dd`.

Autentificētajiem API pieprasījumiem tiek izmantota Authorization galvene:

```http
Authorization: Bearer <access_token>
```
    
## Datu drošība un integritāte

- API pieprasījumu veikšanai tiek izmantots HTTPS.
- Lietotāju autentifikācijai tiek izmantots ASP.NET Core Identity.
- Paroles netiek glabātas atklātā teksta formātā.
- Autentificētajiem API pieprasījumiem tiek izmantots Bearer Token.
- Mobilās lietotnes autentifikācijas informācija tiek glabāta SecureStorage.
- Lietotāji var piekļūt tikai saviem ieradumu datiem.
- Tiek veikta ievadīto datu validācija.
- Tiek novērsta viena ieraduma izpildes atkārtota reģistrēšana vienā datumā.
- Arhivējot ieradumu, tā dati netiek dzēsti.
- Mobilās sinhronizācijas pieprasījumu apstrādei tiek izmantoti MobileReceipt ieraksti.

## Pašreizējie ierobežojumi

- Pirmajai autentifikācijai nepieciešams savienojums ar API.
- Bezsaistes režīms ir pieejams tikai mobilajā lietotnē.
- Tīmekļa vietnes darbībai nepieciešams pieejams API.
- Vēlāk sinhronizētās mobilās lietotnes izmaiņas var pārrakstīt serverī esošās izmaiņas.
