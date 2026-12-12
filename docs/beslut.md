# Beslut

Kort logg över vägval i projektet och varför. Nyaste först.

## .NET 11 i stället för .NET 10 LTS

2026-12-04

Började på .NET 10 eftersom det är LTS. Bytte när EF Core 11 visade sig
kräva `net11.0` och varje Microsoft-paket behövde versionslåsas.

Avgörande: båda versionerna tappar supporten i november 2028. LTS gav
alltså ingen längre livslängd här, bara äldre paket och mer friktion.

.NET 11 kräver Visual Studio 2026 eller nyare. VS 2022 kan inte öppna projekten. Valde 2026.

## SQL Server med EF Core

2026-12-04

Valt framför PostgreSQL. SQL Server finns redan på utvecklingsdatorn, och
det är den vanligaste databasen i svenska .NET-uppdrag. Inget i projektet
kräver något PostgreSQL har och SQL Server saknar.

## Agenten är data, inte kod

2026-12-04

En agent är en rad i databasen: instruktioner, modell, vilka verktyg den
får använda. Alternativet hade varit en klass per agent.

Skälet: det är skillnaden mellan en app och en plattform. Nya agenter ska
kunna läggas till utan att någon kompilerar om något.

## Tak för antal steg per körning

2026-12-04

Varje körning har ett `MaxSteps`. En agentloop som buggar kan annars
anropa modellen hur många gånger som helst, och varje varv kostar pengar.

## Claude Haiku 5.5 under utvecklingen

2026-12-04

Ungefär en tiondels krona per körning, mot runt två kronor på en större
modell. Modellvalet ligger på agenten i databasen, så det går att byta
per agent utan kodändring.

## Rått HTTP-anrop i playground, abstraktion senare

2026-12-04

`playground/` anropar Messages API direkt med HttpClient, utan SDK. Syftet
är att förstå vad som faktiskt skickas och tas emot. Plattformen i `src/`
får ett riktigt abstraktionslager så att modellleverantör kan bytas.

## API-nyckeln ligger i user-secrets

2026-12-04

Aldrig i repot, aldrig i appsettings. Båda playground-projekten delar
samma `UserSecretsId` så att nyckeln bara behöver sättas en gång.

Kön ligger i databasen, inte i en separat kötjänst. Plockas atomärt med UPDLOCK och READPAST. Arbetaren håller ett lease som förnyas efter varje steg; går det ut läggs körningen tillbaka i kön. Alternativet hade varit RabbitMQ eller Azure Service Bus, men då hade kötillståndet legat på ett annat ställe än körningens tillstånd, och återupptagningen blivit svårare att resonera om.
