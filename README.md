# Potato Empire

Jednoosobowy symulator gospodarstwa i produkcji chipsów. Zaczynasz z wiadrem, trzema grządkami i 18 zł. Pierwszą partię przygotowujesz w garażu. Później możesz przekazać uprawę Mai i połączyć sześć maszyn w linię.

## Uruchomienie na PC

1. Pobierz [ZIP z GitHuba](https://github.com/pabloosss/clicker/archive/refs/heads/main.zip) i rozpakuj. Możesz też sklonować repozytorium.
2. W Unity Hub dodaj folder zawierający jednocześnie `Assets`, `Packages` i `ProjectSettings`. Wybierz Unity **2022.3.62f1**. Przy pierwszym imporcie edytor pobierze pakiety, w tym URP 14.
3. Poczekaj na kompilację i utworzenie ustawień renderowania. Otwórz **Assets → Scenes → Farma** i kliknij **Play**. Świat powstaje w chwili startu. Przed włączeniem Play scena zawiera kontroler gry.
4. Kliknij widok Game, aby przejąć mysz. Po ponownym uruchomieniu gra odtwarza zapis. Nową rozgrywkę można rozpocząć w menu Esc.

Jeżeli po imporcie w projekcie brakuje ustawień URP, wybierz **Potato Empire → Przygotuj projekt**. Do zbudowania wersji Windows wybierz File → Build Settings → PC, Mac & Linux Standalone → Windows → Build. Scena Farma jest już na liście.

## Pierwsza partia

1. Podejdź do grządki. Przytrzymaj E lub LPM, żeby przekopać ziemię. Puść i powtórz osobno dla sadzenia i podlewania. Dodaj nawóz. Wzrost trwa 22 sekundy.
2. Wykop ziemniaki. Przytrzymaj **E** i przesuń celownik po bulwach. Przy zbiorze z nawozem w wiadrze powinno być pięć sztuk. Możesz też chwytać je pojedynczo.
3. Podejdź do zlewu w garażu. Kliknij blat, aby zbliżyć widok. Przytrzymaj LPM i szoruj myszą. Przejdź do obierania, a potem do krojenia. W każdej chwili możesz wykonać pojedynczy ruch klawiszem E.
4. Wsyp plasterki do garnka. Gdy staną się złociste, a wskaźnik znajdzie się na zielonym polu, wyjmij je jednym kliknięciem. Dopraw i zapakuj.
5. Przy czerwonym stoisku **SKUP** sprzedaj paczki. Pięć najlepszych paczek pierwszego dnia daje 45 zł. Po kosztach masz 56 zł. W niebieskim sklepie **SPRZĘT** możesz kupić zraszacze lub myjkę.

## Podnoszenie i rzucanie

| Przycisk | Co się stanie |
| --- | --- |
| WASD, mysz, lewy Shift | Ruch, rozglądanie się, bieg |
| LPM na ziemniaku | Chwyt do prawej dłoni |
| E na ziemniaku | Włożenie do niesionego wiadra. Przytrzymaj i prowadź celownik po kolejnych sztukach |
| Q | Wyjęcie sztuki z niesionego wiadra przed rozpoczęciem danej czynności |
| E z ziemniakiem w dłoni | Włożenie do niesionego lub wskazanego wiadra |
| LPM / PPM z ziemniakiem w dłoni | Rzut / upuszczenie. Celowanie w odstawione wiadro wspomaga rzut |
| PPM z pustą prawą dłonią | Odstawienie wiadra na wolnym miejscu |
| E na odstawionym wiadrze | Podniesienie całego wiadra |
| LPM na podświetlonej bulwie w odstawionym wiadrze | Wyjęcie tej konkretnej sztuki |
| F5 / F9 | Zapis / wczytanie |
| Esc | Pauza poza stanowiskiem |

## Praca przy blacie

| Stanowisko | Ruch |
| --- | --- |
| Zlew | Trzymaj LPM i szoruj w dowolnym kierunku |
| Obieranie | Trzymaj LPM i ruszaj w górę i w dół |
| Krojenie | Klikaj LPM, jeden ziemniak na kliknięcie |
| Garnek | Załaduj i wyjmij po 5–9 sekundach |
| Solenie | Trzymaj LPM i potrząsaj solniczką na boki |
| Pakowanie | Trzymaj LPM i przesuwaj narzędzie w poprzek paczki |

**PPM lub Esc** przerywa zbliżenie. Ukończone sztuki pozostają zaliczone. Niedokończoną partię można przełożyć do prawej skrzyni. Skrzynia po lewej służy do odbioru zbiorów Mai. Sąsiednie automaty łączy taśma. Odbieraj gotowe partie, aby zwolnić miejsce.

Zapisy z wersji 0.1 są migrowane przy odczycie. Zapis lokalny to `farma-v1.json` w katalogu Unity `Application.persistentDataPath`. Gra trzyma poprzednią kopię z rozszerzeniem `.bak`. Autozapis działa co 45 sekund gry, po zakupie i przy zamykaniu.

## Sprawdzenie projektu

- W katalogu głównym uruchom `dotnet run --project Tests/Logic.csproj` z .NET 8. Testy korzystają z tych samych definicji co scena. SDK .NET 8 potrzebne jest tylko do tych testów.
- W Unity po starcie Play wybierz **Potato Empire → Sprawdź scenę podczas gry**. Test sprawdza URP, kamerę, trafianie w cele, trasę NavMesh i serializację Unity bez modyfikacji rozgrywki.
- [Projekt gry](GAME_DESIGN.md) · [Postęp i testy ręczne](ROADMAP.md) · [Zasady rozwoju](AGENTS.md)
