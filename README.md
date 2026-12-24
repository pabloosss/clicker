# Potato Empire 0.1.3

Jednoosobowy symulator gospodarstwa i produkcji chipsów. Zaczynasz z wiadrem, trzema grządkami i 18 zł. Pierwszą partię przygotowujesz w garażu. Później możesz przekazać uprawę Mai i połączyć sześć maszyn w linię.

**Wiadro mieści 20 sztuk.** Duży magazyn na lewo od grządek ma od początku **100 miejsc** na nieobrane ziemniaki. Dwie nadstawki powiększą go do 200, a potem 400 sztuk. Przytrzymaj **Tab**, żeby sprawdzić, które maszyny pracują, gdzie stoi produkcja i ile warte są paczki na regale A.

## Uruchomienie na PC

1. Pobierz [ZIP z GitHuba](https://github.com/pabloosss/clicker/archive/refs/heads/main.zip) i rozpakuj. Możesz też sklonować repozytorium.
2. W Unity Hub dodaj folder zawierający jednocześnie `Assets`, `Packages` i `ProjectSettings`. Wybierz Unity **2022.3.62f1**. Przy pierwszym imporcie edytor pobierze pakiety, w tym URP 14.
3. Poczekaj na kompilację i utworzenie ustawień renderowania. Otwórz **Assets → Scenes → Farma** i kliknij **Play**. Świat powstaje w chwili startu. Przed włączeniem Play scena zawiera kontroler gry.
4. Kliknij widok Game, aby przejąć mysz. Po ponownym uruchomieniu gra odtwarza zapis. Nową rozgrywkę można rozpocząć w menu Esc.

Jeżeli po imporcie w projekcie brakuje ustawień URP, wybierz **Potato Empire → Przygotuj projekt**. Do zbudowania wersji Windows wybierz File → Build Settings → PC, Mac & Linux Standalone → Windows → Build. Scena Farma jest już na liście.

## Pierwsza partia

1. Wyceluj w grządkę i kliknij, żeby przekopać ziemię. Przytrzymaj **LPM lub E**, wyceluj i puść, żeby zasadzić ziemniaki. Przytrzymaj przycisk ponownie i przeprowadź strumień wody przez trzy bruzdy. Ciemna ziemia pokazuje, gdzie już dotarła woda.
2. Kliknij, aby rozsypać nawóz. Po 22 sekundach wzrostu podważ plon i puść. Ruch myszą w górę wzmocni wyrzut. Przytrzymaj **E** i poprowadź celownik po bulwach. Z nawożonej grządki zbierzesz pięć sztuk.
3. Podejdź do zlewu w garażu. Kliknij blat, żeby zbliżyć widok. Wykonaj ruch pokazany na ekranie. Po umyciu wszystkich ziemniaków przejdź do obierania, a potem do krojenia.
4. Wsyp plastry do garnka. Gdy wskaźnik znajdzie się na zielonym polu, wyjmij koszyk. Dopraw i zapakuj chipsy.
5. Przy czerwonym stoisku **SKUP** sprzedaj paczki z wiadra. Pięć najlepszych paczek pierwszego dnia daje 45 zł. Po kosztach masz 56 zł. W niebieskim sklepie **SPRZĘT** możesz kupić zraszacze lub myjkę.

## Podnoszenie i rzucanie

| Przycisk | Co się stanie |
| --- | --- |
| WASD, mysz, lewy Shift | Ruch, rozglądanie się, bieg |
| LPM na ziemniaku | Chwyt do prawej dłoni |
| E na ziemniaku | Włożenie do niesionego wiadra. Przytrzymaj i prowadź celownik po kolejnych sztukach |
| Q | Wyjęcie sztuki z niesionego wiadra przed rozpoczęciem danej czynności |
| E z ziemniakiem w dłoni | Włożenie do niesionego lub wskazanego wiadra |
| LPM / PPM z ziemniakiem w dłoni | Rzut / upuszczenie. Celowanie w skrzynię lub odstawione wiadro pokazuje tor i wspomaga rzut |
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
| Krojenie | Klikaj LPM albo przytrzymaj go, żeby nóż pracował w równym rytmie |
| Garnek | Potrząsaj koszykiem na boki, żeby przyspieszyć smażenie. Na zielonym polu kliknij LPM lub E |
| Solenie | Trzymaj LPM i potrząsaj solniczką na boki |
| Pakowanie | Dociśnij zgrzewarkę LPM. Gdy zaświeci się zielona lampka, puść |

Na blatach **E** wykonuje jeden ruch. Przytrzymaj E, aby kontynuować serię. Potrójne uchwyty pozwalają obrabiać do trzech sztuk naraz. **PPM lub Esc** kończy zbliżenie i zachowuje ukończone sztuki. Po odejściu od garnka olej dalej się grzeje. Pilnuj wskaźnika na ekranie.

## Magazyn przy polu

Obie komory dzielą wspólny limit. Przy odkładaniu klawiszem E gra kieruje ziemniaki do właściwej komory. Przy rzucie trzeba trafić w odpowiedni otwór.

| Klawisz | Działanie |
| --- | --- |
| E | Odłóż towar z dłoni lub wsyp zawartość wiadra. Jeśli zostały 3 wolne miejsca, z pełnego wiadra przejdą 3 ziemniaki, a 17 zostanie w środku |
| E z pustym wiadrem | Nabierz do 20 sztuk ze wskazanej komory |
| R | Dobierz zgodne ziemniaki do częściowo pełnego wiadra |
| Q | Przełóż jedną sztukę. Z pustym wiadrem lub bez wiadra wyjmij jedną do prawej dłoni |
| F | Po zakupie podajnika włącz lub zatrzymaj dopływ do maszyn |

Obrane ziemniaki, chipsy i partie w trakcie pracy odkładaj na regały w garażu.

## Regały i wysyłka

Po prawej stronie garażu stoi zielony regał **A**, po lewej niebieski **B**. Każdy ma trzy skrzynie po 20 miejsc. Podejdź do skrzyni i wyceluj w nią. Podświetlona krawędź i podpowiedź wskazują, dokąd trafi towar.

| Przycisk | Przy skrzyni |
| --- | --- |
| E | Odłóż ziemniaka z prawej dłoni lub partię z niesionego wiadra. Z pustym wiadrem odbierz partię |
| Q | Odłóż jedną całą bulwę. Gdy nic nie niesiesz lub wiadro jest puste, wyjmij jedną do ręki |
| R | Dobierz zawartość wskazanej skrzyni do zgodnej partii w wiadrze, jeśli zmieści się w całości |
| LPM | Z ziemniakiem w dłoni rzuć do wskazanej skrzyni. Z wolną dłonią działa jak E |
| F | Po zakupie właściwej maszyny włącz lub wyłącz podajnik danego regału |

Przy odkładaniu klawiszem E lub Q gra poszuka miejsca na tym samym regale. Jeśli go zabraknie, zachowasz cały ładunek. Rozpoczętą partię możesz odłożyć do pustej skrzyni i później dokończyć. W fizycznym rzucie liczy się konkretny pojemnik. Zielony tor oznacza zgodny produkt i wolne miejsce, pomarańczowy ostrzega przed odbiciem.

Nowo zatrudniona Maja korzysta z magazynu przy polu lub wolnej myjki. W sklepie można przełączyć jej trasę na **B1**. Podajnik B przenosi surowe ziemniaki z B1 do myjki. Podajnik A odbiera paczki z pakowarki do pierwszej wolnej skrzyni A. Oba są początkowo wyłączone. Przy pełnym regale paczki zostają w pakowarce.

W **SKUPIE** wybierz **E** dla zawartości wiadra lub **F** dla wszystkich gotowych paczek z A1, A2 i A3. Wycenę widać przed sprzedażą. Premia za sprzedaż dwunastej paczki przysługuje raz dziennie.

## Ulepszenia i automatyzacja

W sklepie **SPRZĘT** wybierz zakładkę **Pole i zbiór**, **Produkcja** albo **Rozbudowa**. Czwarta zakładka **Automatyzacja** pozwala przełączać urządzenia i zmienić cel dostaw Mai.

- Zbierak za 24 zł ułatwia szybkie zbieranie z przytrzymanym E. Potrójne uchwyty za 44 zł skracają pracę przy blatach.
- Sadzarka, zraszacze i dozownik nawozu przygotowują plony. Maja zbiera je i dostarcza do magazynu.
- Podajnik wysyła surowe do myjki, a umyte do obieraczki. Napęd przyspiesza automaty i taśmy.
- Aby sprzedawać bez biegania do skupu, kup stały odbiór i włącz **Pakowarka → regał A**. Kurier zabierze paczki 30 sekund po pojawieniu się pierwszej partii. Możesz wstrzymać odbiór albo wcześniej wysłać towar ręcznie.

## Zapis

Format 4 odczytuje zapisy z wersji 0.1, 0.1.1 i 0.1.2. Zatrudniona wcześniej Maja zachowuje trasę B1 do chwili zmiany w sklepie. Stara prawa skrzynia odpowiada A1, a lewa B1. Zapis lokalny to `farma-v1.json` w katalogu Unity `Application.persistentDataPath`. Gra trzyma poprzednią kopię z rozszerzeniem `.bak`. Autozapis działa co 45 sekund gry, po zakupie i przy zamykaniu.

## Sprawdzenie projektu

- W katalogu głównym uruchom `dotnet run --project Tests/Logic.csproj` z .NET 8. Testy korzystają z tych samych definicji co scena. SDK .NET 8 potrzebne jest tylko do tych testów.
- W Unity po starcie Play wybierz **Potato Empire → Sprawdź scenę podczas gry**. Test sprawdza URP, kamerę, trafianie w cele, trasę NavMesh, siedem odgłosów i serializację Unity. W osobnej scenie fizycznej wykonuje 64 rzuty do kopii skrzyń i komór magazynu bez ingerencji w stan farmy.
- [Projekt gry](GAME_DESIGN.md) · [Postęp i testy ręczne](ROADMAP.md) · [Zasady rozwoju](AGENTS.md)
