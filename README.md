# Potato Empire

Jednoosobowy symulator gospodarstwa i produkcji chipsów. Zaczynasz z wiadrem, trzema grządkami i 18 zł. Pierwszą partię przygotowujesz w garażu. Później możesz przekazać uprawę Mai i połączyć sześć maszyn w linię.

## Uruchomienie na PC

1. Pobierz [ZIP z GitHuba](https://github.com/pabloosss/clicker/archive/refs/heads/main.zip) i rozpakuj. Możesz też sklonować repozytorium.
2. W Unity Hub dodaj folder zawierający jednocześnie `Assets`, `Packages` i `ProjectSettings`. Wybierz Unity **2022.3.62f1**. Przy pierwszym imporcie edytor pobierze pakiety, w tym URP 14.
3. Poczekaj na kompilację i utworzenie ustawień renderowania. Otwórz **Assets → Scenes → Farma** i kliknij **Play**. Świat powstaje w chwili startu. Przed włączeniem Play scena zawiera kontroler gry.
4. Kliknij widok Game, aby przejąć mysz. Po ponownym uruchomieniu gra odtwarza zapis. Nową rozgrywkę można rozpocząć w menu Esc.

Jeżeli po imporcie w projekcie brakuje ustawień URP, wybierz **Potato Empire → Przygotuj projekt**. Do zbudowania wersji Windows wybierz File → Build Settings → PC, Mac & Linux Standalone → Windows → Build. Scena Farma jest już na liście.

## Pierwsze 56 zł na koncie

- Podejdź do grządki. Wyceluj w ziemię. Przytrzymaj E, puść i powtórz osobno dla kopania, sadzenia i podlewania. Dodaj nawóz. Wzrost trwa 22 sekundy.
- Zbierz plon do wiadra. W garażu przejdź od lewej przez zlew, obieranie i krojenie. Przytrzymuj E lub lewy przycisk myszy, aż pasek się wypełni.
- Wsyp plasterki do garnka. Gdy wskaźnik jest na zielonym polu, wyjmij chipsy. Posól je i zapakuj.
- Podejdź do czerwonego stoiska **SKUP** po prawej stronie garażu. Sprzedaż pięciu dobrych paczek pierwszego dnia daje 45 zł. Po kosztach masz 56 zł. W niebieskim sklepie **SPRZĘT** możesz kupić zraszacze lub myjkę.
- Maszyny uruchamiają się po załadunku. Dwa sąsiednie automaty łączy taśma. Odbieraj gotowe partie, aby zwolnić miejsce. Skrzynia po prawej służy do zamiany partii, a po lewej do odbioru zbiorów Mai.

| Sterowanie | Działanie |
| --- | --- |
| WASD, mysz, lewy Shift | Ruch, rozglądanie się, bieg |
| Przytrzymaj E lub LPM | Praca, załadunek, podnoszenie, sprzedaż |
| PPM | Odłóż wiadro na wolnym miejscu |
| F5 / F9 | Zapis / wczytanie |
| Esc | Pauza, sterowanie, zapis, nowa gra |

Zapis lokalny to `farma-v1.json` w katalogu Unity `Application.persistentDataPath`. Gra trzyma poprzednią kopię z rozszerzeniem `.bak`. Autozapis działa co 45 sekund gry, po zakupie i przy zamykaniu.

## Sprawdzenie projektu

- W katalogu głównym uruchom `dotnet run --project Tests/Logic.csproj` z .NET 8. Testy korzystają z tych samych definicji co scena. SDK .NET 8 potrzebne jest tylko do tych testów.
- W Unity po starcie Play wybierz **Potato Empire → Sprawdź scenę podczas gry**. Test sprawdza URP, kamerę, trafianie w cele, trasę NavMesh i serializację Unity bez modyfikacji rozgrywki.
- [Projekt gry](GAME_DESIGN.md) · [Postęp i testy ręczne](ROADMAP.md) · [Zasady rozwoju](AGENTS.md)
