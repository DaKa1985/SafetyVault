# SafetyVault

SafetyVault hilft dabei, auf Notfälle vorbereitet zu sein: Es verwaltet Checklisten für
Notfallrucksäcke, behält die Haltbarkeit von Vorräten im Blick und speichert wichtige Dokumente
verschlüsselt, damit man sie im Ernstfall von überall abrufen kann.

Das Projekt entstand als Übungsprojekt zur Vorbereitung auf meine Abschlussprüfung als
Fachinformatiker für Anwendungsentwicklung. Es vereint eine WPF-Desktop-App (MVVM) mit einer ASP.NET Core Web API,
einer SQL-Server-Datenbank im Docker-Container und JWT-Authentifizierung. Dokumente werden in der API mit
AES-256-GCM verschlüsselt und im Azure Blob Storage abgelegt (lokal mit dem Emulator Azurite). Geplant sind ein
Web-Client für das Smartphone und das Deployment nach Azure.

## Funktionen

| Modul              | Beschreibung                                                                                                                        | Stand        |
| ------------------ | ----------------------------------------------------------------------------------------------------------------------------------- | ------------ |
| Checklisten        | Eigene Checklisten anlegen, Artikel mit Soll- und Ist-Menge zuordnen und als gepackt abhaken                                        | ✅ fertig    |
| Vorräte            | Chargen mit Menge und Mindesthaltbarkeitsdatum erfassen; eine Ampel zeigt, was bald abläuft                                         | ✅ fertig    |
| Benutzerkonten     | Registrierung und Anmeldung per JWT, Login und Logout im Desktop-Client; jeder Benutzer sieht nur seine eigenen Daten               | ✅ fertig    |
| Dokumenten-Tresor  | Wichtige Unterlagen (PDF, JPG, PNG) verschlüsselt hochladen, auflisten, herunterladen und direkt öffnen sowie löschen             | ✅ fertig    |
| Web-Zugriff        | Checklisten und Dokumente unterwegs per Smartphone oder Browser abrufen (Blazor)                                                    | 🗓️ geplant   |
| Benachrichtigungen | Hinweise auf ablaufende Vorräte (Azure Service Bus)                                                                                 | 🗓️ geplant   |

## Screenshots

| Anmeldung                                    | Checklisten                                             |
| -------------------------------------------- | ------------------------------------------------------- |
| ![Login-Ansicht](docs/screenshots/login.png) | ![Checklisten-Reiter](docs/screenshots/checklisten.png) |

| Vorräte                                                    | Dokumente                                                         |
| ---------------------------------------------------------- | ----------------------------------------------------------------- |
| ![Vorrats-Reiter mit Ampel](docs/screenshots/vorraete.png) | ![Dokumenten-Tresor mit Dateiliste](docs/screenshots/dokumente.png) |

## Architektur

Ein zentrales Backend versorgt alle Clients. Die Clients greifen nie direkt auf die Datenbank oder den
Dateispeicher zu, sondern nur über die API.

```mermaid
flowchart LR
    WPF[WPF-Desktop-App<br/>MVVM] -->|HTTPS + JWT| API[ASP.NET Core<br/>Web API]
    WEB[Web-Client<br/>Blazor 🗓️] -.->|HTTPS + JWT| API
    API -->|EF Core| DB[(SQL Server<br/>Docker)]
    API -->|AES-256-GCM verschlüsselt| BLOB[(Azure Blob Storage<br/>lokal: Azurite)]
    API -.-> BUS[Azure<br/>Service Bus 🗓️]
```

Gemeinsame Datenmodelle (DTOs) und Regeln liegen im Projekt `SafetyVault.Shared` und werden
von API und Clients genutzt.

## Tech-Stack

**Umgesetzt**

- C# / .NET 10
- WPF mit MVVM-Muster
- ASP.NET Core Web API (REST)
- Entity Framework Core (Code-First, Migrationen)
- MS SQL Server 2022 im Docker-Container, Docker Compose, Portainer
- Azure Blob Storage SDK, lokal gegen den Emulator Azurite (Docker)
- Verschlüsselung mit AES-256-GCM (`System.Security.Cryptography`)
- Authentifizierung mit JWT, Kennwörter als Hash
- Unit-Tests mit xUnit, Systemtests nach Testmatrix
- Git & GitHub

**Geplant 🗓️**

- Blazor (Web-Client)
- Azure (Blob Storage in der Cloud, Key Vault, Service Bus, App Service)
- Containerisierung der API & CI/CD mit GitHub Actions
- Integrationstests

## Technische Schwerpunkte

- **MVVM ohne Framework:** eigene `RelayCommand`- und `AsyncRelayCommand`-Klassen sowie ein
  Dialog-Service. Die Logik bleibt so unabhängig von der Oberfläche und testbar.
- **Getrennte DTOs je Richtung:** Eingabe- und Ausgabemodelle sind getrennt. Das schützt vor
  Overposting (Clients können keine Felder setzen, die sie nicht setzen dürfen).
- **Result Pattern:** Services liefern ein Ergebnisobjekt statt HTTP-Statuscodes. Erst der
  Controller übersetzt es in `200`, `201`, `404` oder `409`.
- **Datenbank in 3. Normalform:** Abgeleitete Werte (z. B. „gepackt“ oder „Tage bis
  Ablauf“) werden berechnet statt gespeichert; Eindeutigkeit wird über Unique Indizes abgesichert.
- **Sicherheit:** Kennwörter nur als Hash, JWT mit Prüfung von Aussteller, Empfänger,
  Laufzeit und Signatur. Beim Login gibt es keine Hinweise darauf, ob ein Benutzer existiert.
- **Datenhoheit:** Jeder Benutzer sieht nur seine eigenen Daten. Die Benutzer-Id kommt ausschließlich
  aus dem geprüften Token, nie aus der Anfrage; fremde Datensätze werden mit `404` beantwortet
  (Schutz vor IDOR). Namen sind pro Benutzer eindeutig, damit keine Fehlermeldung fremde Daten verrät.
- **Dokumenten-Tresor mit eigener Verschlüsselung:** Dateien werden in der API mit AES-256-GCM verschlüsselt,
  bevor sie in den Blob Storage gehen – zusätzlich zur Verschlüsselung des Cloud-Anbieters (Defense in Depth).
  Der Authentifizierungs-Tag deckt jede Manipulation auf. Der Schlüssel liegt nie im Repo und nie neben den Daten.
- **Katalog und Regal:** Metadaten (Name, Typ, Größe, Nonce, Tag) liegen in SQL, die verschlüsselte Datei im
  Blob Storage unter einem nichtssagenden Namen `{userId}/{GUID}`. Gespeichert wird nur der Blob-Name, keine Adresse –
  der Wechsel von Azurite zu Azure ist reine Konfiguration.
- **Dateiprüfung über Magic Bytes:** Die API vertraut weder Dateiendung noch angegebenem Typ, sondern prüft die
  ersten Bytes der Datei (Positivliste PDF, JPG, PNG; max. 10 MB). Eine umbenannte Textdatei wird mit einer
  verständlichen Meldung abgelehnt.
- **Durchdachtes Löschen:** Erst der Datenbankeintrag, dann der Blob. Scheitert der zweite Schritt, bleibt höchstens
  eine unsichtbare Datei zurück statt eines Eintrags, der ins Leere zeigt.
- **Robuster Desktop-Client:** Lange Aktionen laufen asynchron, die Oberfläche bleibt bedienbar. Erwartbare Fehler
  (API nicht erreichbar, Datei gesperrt, ungültige Datei) führen zu verständlichen Meldungen ohne technische Details –
  nie zum Absturz. Zahlen und Daten erscheinen im deutschen Format.
- **Login im Desktop-Client:** Der Token wird im gemeinsam genutzten `HttpClient` hinterlegt, Daten werden
  erst nach der Anmeldung geladen. Der angezeigte Benutzername kommt vom Server. Beim Abmelden werden Token,
  Eingabefelder **und alle geladenen Daten** geleert, damit der nächste Benutzer nichts vom vorherigen sieht.
- **Keine Geheimnisse im Repo:** User Secrets und `.env`; die Git-Historie ist mit gitleaks geprüft.
  Bewusst ohne Demo-Benutzer mit festem Kennwort.
- **Testbare Zeit:** Datumslogik nutzt `TimeProvider`, damit Unit-Tests mit einer festen
  Uhr laufen.

## Lokal starten

### Voraussetzungen

- Windows mit [.NET 10 SDK](https://dotnet.microsoft.com/download) (der WPF-Client läuft nur unter Windows)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) für SQL Server und Azurite
  (das SQL-Server-Image gibt es nur für x86-64; auf ARM-Rechnern einen lokal installierten SQL Server verwenden –
  Azurite läuft auch auf ARM)
- EF-Core-Werkzeug: `dotnet tool install --global dotnet-ef`

### 1. Datenbank und Dateispeicher starten

```powershell
git clone https://github.com/DaKa1985/SafetyVault.git
cd SafetyVault
copy .env.example .env        # in .env ein eigenes, starkes sa-Kennwort eintragen
docker compose up -d          # startet SQL Server, Azurite und Portainer
```

### 2. Geheimnisse der API setzen (User Secrets, landen nicht im Repo)

```powershell
# Verbindungszeichenfolge – Kennwort wie in .env
dotnet user-secrets set "ConnectionStrings:SafetyVaultDb" "Server=127.0.0.1,1433;Database=SafetyVault;User Id=sa;Password=<dein-Kennwort>;TrustServerCertificate=True" --project src\SafetyVault.Api

# Zufälliger Signaturschlüssel für JWT (64 Bytes, Base64)
$bytes = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($bytes)) --project src\SafetyVault.Api

# Zufälliger Schlüssel für die Dokumenten-Verschlüsselung (32 Bytes = AES-256, Base64)
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Vault:EncryptionKey" ([Convert]::ToBase64String($bytes)) --project src\SafetyVault.Api

# Blob Storage: lokaler Emulator Azurite (öffentlicher Entwicklungs-Wert, kein echtes Geheimnis)
dotnet user-secrets set "ConnectionStrings:BlobStorage" "UseDevelopmentStorage=true" --project src\SafetyVault.Api
```

### 3. Datenbank anlegen und API starten

```powershell
dotnet dev-certs https --trust
dotnet ef database update --project src\SafetyVault.Api
dotnet run --project src\SafetyVault.Api --launch-profile https
```

Die API läuft dann unter `https://localhost:7247`. Beim Start legt sie den Blob-Container `documents` an, falls er
noch fehlt – Azurite muss dafür laufen.

### 4. Benutzer registrieren

Die Datenbank startet bewusst leer. In Visual Studio `src/SafetyVault.Api/auth.http` öffnen und die Anfrage
`POST /api/auth/register` mit eigenem Benutzernamen, eigener E-Mail und eigenem Kennwort senden (erwartet `201 Created`).

### 5. Desktop-Client starten

```powershell
dotnet run --project src\SafetyVault.Wpf
```

Mit dem registrierten Benutzer anmelden, eine Checkliste anlegen und loslegen. Im Reiter „Dokumente“ lassen sich
PDF-, JPG- und PNG-Dateien (bis 10 MB) verschlüsselt ablegen.

### Tests

```powershell
dotnet test
```

## Fahrplan

- [x] Checklisten-Modul (API + WPF)
- [x] Datenbank mit EF Core und Docker
- [x] Vorrats-Modul mit Haltbarkeits-Ampel
- [x] Unit-Tests
- [x] Registrierung und Login mit JWT
- [x] Datenhoheit pro Benutzer, Login und Logout im WPF-Client
- [x] Eigene Checklisten anlegen
- [x] Verschlüsselung (AES-256-GCM) und Anbindung an Blob Storage mit Azurite
- [x] Dokumente hochladen, abrufen und löschen (API + WPF)
- [ ] Web-Client mit Blazor (Dokumente und Checklisten abrufen)
- [ ] Benachrichtigungen über Azure Service Bus
- [ ] Integrationstests
- [ ] Containerisierung und Deployment nach Azure mit CI/CD-Pipeline
