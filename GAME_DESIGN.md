# Potato Empire • projekt gry

## Obietnica dla gracza

Gracz poznaje każdą pracę, zanim przekaże ją maszynie. Na początku osobiście pilnuje oleju i przenosi zawartość wiadra. W miarę rozwoju firmy obserwuje to samo przetwarzanie z boku, odbiera paczki i wybiera kolejne wąskie gardło do usunięcia. Pierwszym celem jest udana sprzedaż w ciągu kilku minut, końcowym celem prototypu jest linia zasilana przez pracownika.

## Świat i pierwsza partia

Małe gospodarstwo mieści trzy grządki, miejsce na trzy kolejne, otwarty garaż, stragan kupca i sklep z komputerem. Wykopanie uwalnia pojedyncze ziemniaki. Każda bulwa ma identyfikator, jakość, położenie, obrót i prędkość. Gracz chwyta ją do prawej ręki, upuszcza, rzuca lub przekłada do wiadra trzymanego lewą ręką. Przytrzymanie E pozwala zebrać kilka sztuk kolejnymi ruchami celownika. Podświetlenie wskazuje wybraną sztukę. Wspomaganie celowania uwzględnia przeszkody.

Wiadro mieści do pięciu sztuk na jednakowym etapie obróbki. Może zawierać ziemniaki z różnych grządek. Jakość partii to średnia ocen bulw zaokrąglona w dół. Z odstawionego wiadra można wybrać konkretną bulwę. Przy rzucie gra wykrywa przecięcie otworu wiadra od góry między krokami fizyki. Pełne wiadro odbija kolejną sztukę. Ziemniak wyrzucony za ogrodzenie wraca na ścieżkę.

## Obróbka ręczna

Zbliżenie na blat pozwala operować myszą bez jednoczesnego obracania kamery. Szorowanie usuwa brud, pionowe ruchy zdejmują skórkę, kliknięcia tną ziemniaki, poziome ruchy doprawiają i zamykają paczki. Każde naciśnięcie E zastępuje jeden ruch. PPM lub Esc przerywa pracę bez utraty ukończonych sztuk. W trakcie częściowej obróbki wyjęcie pojedynczej sztuki jest zablokowane do zakończenia etapu.

Po podlaniu plony rosną 22 sekundy. Normalny zbiór daje cztery porcje o jakości 90. Nawóz podczas wzrostu zwiększa plon do pięciu porcji o jakości 100. W garnku można wyjąć chipsy po 2 sekundach. Przed piątą sekundą tracą 25 punktów, od 5 do 9 sekund zachowują pełną jakość, później tracą 55 punktów. Przypalone nadal można sprzedać. Frytkownica pilnuje tego samodzielnie.

## Finanse

| Pozycja | Kwota |
| --- | ---: |
| Kapitał początkowy | 18 zł |
| Sadzeniaki / nawóz | 2 zł / 1 zł |
| Olej / sól / opakowanie na partię | 2 zł / 1 zł / 1 zł |
| Sprzedaż porcji ziemniaków | 2 zł |
| Bazowa cena paczki | 7 zł |
| Premia za pierwsze 12 paczek dziennie | 18 zł |
| Zlecenie przy saldzie poniżej 2 zł | 10 zł |

Doba trwa osiem minut i zaczyna się o 7 rano. Cena bazowa zmienia się w czterodniowym cyklu o 0, +1, −1 i +2 zł. Jakość od 95 dodaje 2 zł, od 80 dodaje 1 zł, od 60 nie zmienia ceny, niższa odejmuje 3 zł. Komputer pokazuje przepływy gotówki, w tym zakupy inwestycyjne, produkcję i sprzedaż. Koszty przetwarzania naliczane są przy zmianie produktu. Ujemne saldo można odbudować, sprzedając plony albo pomagając przy dostawie w skupie.

## Automatyzacja

Każdy automat ma jeden bufor. Po załadowaniu przetwarza partię przez czas z katalogu, a potem oddaje ją graczowi lub przesuwa przez 1,15 sekundy do następnego automatu. Zajęte stanowisko blokuje poprzednie. Zatrzymanie linii nie usuwa towaru. Przenośniki łączą kolejne stanowiska po zakupie obu urządzeń.

| Inwestycja | Koszt | Efekt |
| --- | ---: | --- |
| Zraszacze | 32 zł | Natychmiastowe podlewanie po sadzeniu |
| Myjka | 45 zł | 3 s, automatyczny odbiór od Mai |
| Obieraczka | 55 zł | 3,8 s |
| Krajalnica | 65 zł | 2,4 s |
| Frytkownica | 95 zł | 6 s, bez ryzyka przypalenia |
| Dozownik soli | 70 zł | 2 s |
| Pakowarka | 110 zł | 4 s |
| Maja | 85 zł | Uprawa i dostawy, dodatkowe 4 zł za zbiór |
| Druga działka | 75 zł | Trzy dodatkowe grządki |

Maja zbiera najpierw dojrzałe plony, a następnie zajmuje się podlewaniem i siewem. Dostarcza ziemniaki do wolnej myjki albo do lewej skrzyni. Gracz może zawsze przejąć zadanie. Po każdej dostawie rośnie szybkość pracy i ruchu, maksymalnie o 60%. Co trzy dostawy Maja odpoczywa przez 12 sekund. W sklepie można wstrzymać i wznowić pracę. W prototypie ostatnie paczki odbiera i sprzedaje gracz.

## Architektura

- `Farm` przechowuje stan, pozycje, partie, rozliczenia i zegary. `Business` obsługuje wspólne reguły pracy ręcznej i automatycznej. Zmiany stanu zachodzą po zakończeniu czynności.
- `Products`, `Recipes` i `Machines` są katalogami ScriptableObject. Kolejność pozycji odpowiada etapom produkcji i identyfikatorom zakupów. Zmiana kolejności wymaga migracji.
- `Ranch` w scenie Farma buduje świat, wiąże zasoby i obsługuje kamerę, sterowanie oraz HUD. `Yard` odpowiada za modele, ścieżki i animacje. Statyczne siatki są łączone według materiału. `PotatoPhysics` przypisuje każdej bulwie obiekt z Rigidbody i SphereCollider aż do krojenia. Luźne sztuki mają aktywną fizykę. W czasie przenoszenia, przy blacie i na taśmach obiekty są kinematyczne. Po krojeniu `Cargo` wyświetla porcje i paczki. Oba rodzaje modeli wracają do swoich pul.
- `Stroke` rozpoznaje ruchy przy blacie. `Interaction` przełącza kamerę i sterowanie. `Bench` ustawia narzędzia, produkty i efekty. `Foley` odtwarza krótkie odgłosy z Resources/Foley.
- `SaveGame` zapisuje stan w JSON z plikiem tymczasowym i kopią poprzedniej wersji. Po odtworzeniu świata pracownik ponownie wyznacza cel. Zapis w wersji 2 zachowuje liczbę ukończonych sztuk, zawartość obu dłoni, lot luźnych ziemniaków, wzrost, smażenie, pracę maszyn i postęp na taśmach. Po odczycie wraca zwykły widok FPP. Migracja z wersji 1 nadaje osobne identyfikatory całym ziemniakom w istniejących partiach.
- Zmiana rozmiaru buforów, liczby stanowisk albo działek wymaga nowej wersji formatu zapisu i testu migracji.

## Kierunek rozwoju

Po ustabilizowaniu garażu kolejnym celem jest swobodne ustawianie urządzeń w hali. Następnie dochodzą receptury i marka, kontrakty, dostawy do miasteczka i kolejne role. Docelowy etap obejmuje wiele zakładów, niezależne zespoły i eksport. Szczegóły oraz granice obecnej wersji opisuje ROADMAP.md.
