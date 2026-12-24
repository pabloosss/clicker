# Potato Empire • postęp

Zaznaczenie oznacza implementację w kodzie. Testy uruchomieniowe mają osobną listę. Projekt jest prototypem na PC.

## 0.1 • gospodarstwo i garaż

- [x] Kamera FPP, widoczne dłonie, WASD, bieg, działania myszą i E.
- [x] Scena Farma, modele low-poly, garaż, oświetlenie, cykl dobowy i polski HUD.
- [x] Kopanie, sadzenie, podlewanie, nawóz, wzrost i zbiór do wiadra.
- [x] Odkładanie i podnoszenie wiadra oraz skrzynia do wymiany partii.
- [x] Mycie, obieranie, krojenie, smażenie z oknem jakości, solenie, pakowanie.
- [x] Skup ziemniaków i paczek, dzienna premia, zlecenie ratunkowe i komputer z bilansem.
- [x] Sklep, sześć automatów na stałych stanowiskach, taśmy i zatrzymanie przy pełnym buforze.
- [x] Zraszacze, zakup działki i zatrudnienie Mai z transportem, doświadczeniem, przerwami i płacą.
- [x] Zapis, wczytanie, kopia zapasowa, autozapis i rozpoczęcie od nowa.

## Weryfikacja 0.1

- [x] Kompilacja skryptów wykonawczych C# z bibliotekami UnityEngine 2022.3.62 poza edytorem.
- [x] Testy logiki .NET, w tym 48 000 kroków symulacji i kontrola liczby porcji po odtworzeniu stanu. Praca NPC w tym teście symuluje dotarcie do celu, pomija przejście po mapie.
- [x] Sprawdzenie składni YAML, odwołań w scenie, prefabie i katalogach oraz identyfikatorów .meta.
- [ ] Pierwszy import w Unity, kompilacja skryptów edytora, Play i test z menu Potato Empire.
- [ ] Kontrola cieni, materiałów, tekstów, dłoni, widoku przy 16:9 i 16:10 oraz kolizji.
- [ ] Ręczne przejście od grządki do sprzedaży, zakup maszyny i obserwacja trasy Mai na obu działkach.
- [ ] Zapis F5 w trakcie pracy taśmy, F9, ponowne otwarcie programu i sprawdzenie pliku zapasowego.
- [ ] Build Windows i pomiar wydajności oraz alokacji w Profilerze.

## 0.1.1 • podnoszenie i praca ręczna

- [x] Osobny obiekt i identyfikator każdego ziemniaka, fizyka lotu, odbić i toczenia.
- [x] Chwyt, upuszczanie, rzut, wybór sztuki z wiadra, szybkie zbieranie celownikiem i podświetlenie.
- [x] Wiadro na pięć sztuk, mieszanie jakości i zachowanie produktów przy przepełnieniu.
- [x] Zbliżenie na stół, czyszczenie, obieranie, krojenie, solenie i pakowanie na ruchy. Zmiana koloru podczas smażenia.
- [x] Pył przy kopaniu, skórki, strumień wody, dźwięki uderzeń i narzędzi.
- [x] Migracja poprzednich zapisów, odtworzenie pozycji i prędkości bulw oraz częściowo wykonanej pracy.
- [x] Kompilacja skryptów wykonawczych poza edytorem i 69 testów logiki .NET.
- [ ] W Play sprawdzić chwyt z różnych odległości, rzuty do pełnego i pustego wiadra, trafienia w blat, gesty przy różnym DPI i głośność efektów.
- [ ] W Play wczytać zapis z wersji 0.1, a następnie wykonać zapis i odczyt podczas lotu, pracy przy stole oraz transportu na taśmie.

## 0.1.2 • ręczna produkcja i magazyn

- [x] Łopatka, sadzenie na zwolnienie przycisku, podlewanie trzech bruzd, nawóz i siła wyrzutu przy zbiorze.
- [x] Rzut od dłoni ze wskazaniem toru i miejsca, odstawianie wiadra przy przeszkodach, animowanie przenoszenia towaru.
- [x] Plamy ziemi, skórki, rytmiczne cięcie, potrząsanie koszykiem, naprzemienne solenie i zgrzewarka z lampką. Dźwięki wody, drewna i smażenia.
- [x] Dwa regały po trzy skrzynie, odkładanie po sztuce i partiami, częściowa obróbka, dostawy do B1, dwa podajniki i wysyłka z A.
- [x] Format zapisu 3 z migracją z formatów 1 i 2.

### Weryfikacja 0.1.2

- [x] Kompilacja skryptów gry i pomocniczego testu rzutów z bibliotekami UnityEngine 2022.3.62 poza edytorem. Sprawdzenie YAML i odwołań zasobów.
- [x] 128 testów logiki .NET. Obejmują 2000 losowych operacji magazynowych, 216 obliczonych torów do skrzyń i 15 do wiadra. Obliczenia torów pomijają kolizje silnika.
- [x] Symulacja czterech dób i opróżnienia linii. 15 695 kroków, 41 zatrzymań i wznowień po wysyłce, 524 sprzedane paczki. Co krok sprawdzono stan towaru i pieniędzy. Przybycie Mai do celu jest symulowane.
- [ ] W Play uruchomić test z menu Potato Empire. Obejmuje 48 dodatkowych rzutów w scenie PhysX z kopiami ścian skrzyń.
- [ ] W Play sprawdzić tor i odbicia przy pełnej skrzyni i wiadrze, widoczność etykiet, kolizje, tempo ruchów, głośność i zbliżenia na różnych proporcjach obrazu.
- [ ] Sprawdzić przejście od pierwszego sadzenia do sprzedaży, zapis z wcześniejszej wersji w JsonUtility, wizualny przebieg dostaw i obciążenie w Profilerze.

## 0.1.3 • większe zbiory i automatyzacja

- [x] Wiadro na 20 sztuk, warstwy bulw, partie do 20 sztuk w garażu, praca seriami i potrójne uchwyty.
- [x] Magazyn przy polu na 100 nieobranych ziemniaków, rozbudowa do 200 i 400, podział na surowe i umyte, przeładunek z pozostawieniem nadmiaru.
- [x] 18 pozycji sklepu, panel sterowania automatami, zbierak, sadzarka, dozownik nawozu, napęd linii, podajnik, kurier i monitor pod Tab.
- [x] Format zapisu 4 z migracją formatów 1–3. Sprawdzenie starych pozycji gracza, wiadra i luźnych sztuk w miejscu nowego magazynu.
- [x] 190 testów logiki .NET. W tym pełna obróbka 20 sztuk z zapisem i wznowieniem, 72 trajektorie do nowych komór oraz symulacja 16 199 kroków. Przy wstrzymaniu odbioru przez dwie doby magazyn osiągnął 400/400. Po odblokowaniu sprzedano 1050 paczek z 1050 bulw. Dojście Mai do celu jest symulowane.
- [x] Kompilacja skryptów wykonawczych oraz testu rzutów z bibliotekami UnityEngine poza edytorem i walidacja zasobów.
- [ ] W Play sprawdzić 64 rzuty PhysX z menu, ergonomię wiadra, Tab, zbliżenia i czytelność sklepu.
- [ ] Sprawdzić drogę Mai do obu celów, zapis Unity podczas dostawy, widoczność transportu i wydajność przy pełnym magazynie.

## 0.2 • mały biznes

- [ ] Wymienne narzędzia, kopaczka, taczka i ręczne przesypywanie zawartości pojemników.
- [ ] Nalewanie oleju, temperatura, świeżość, regulacja grubości plastrów i dozowanie przypraw.
- [ ] Smaki od papryki i cebuli po wasabi i truflę, własne mieszanki oraz receptury.
- [ ] Nazwa, logo, gramatura, projekt paczki, własne ceny, opinie i marketing.
- [ ] Zmienny popyt i podaż, koszty jednostkowe, marże, podatki i rachunki.
- [ ] Pogoda, susza, stonka, awarie i inne wydarzenia losowe.
- [ ] Miasteczko, mieszkańcy, bank, sklepy, hurtownia, salon pojazdów i kontrakty na dostawy.

## 0.3 • manufaktura

- [ ] Traktor, kombajn, dostawczak i wózek widłowy z możliwością prowadzenia.
- [ ] Hala, obracanie i przenoszenie maszyn, budowanie własnych połączeń.
- [ ] Prędkości taśm, rozdzielacze, łączniki, sortowniki, magazyny, czujniki, energia i naprawy.
- [ ] Kartony, palety, kontrola jakości, magazynowanie i wysyłka.
- [ ] Role operatora, pakowacza, zbieracza, magazyniera, mechanika i kierowcy.
- [ ] Cechy postaci, harmonogramy, podwyżki i odejścia.

## 0.4 • fabryka

- [ ] Kierownicy zmian i technolodzy, laboratorium smaków i pełne delegowanie sprzedaży.
- [ ] Flota, supermarkety, kontrola sanitarna, konkurenci i regionalne rynki.

## 1.0 • imperium

- [ ] Wiele gospodarstw i zakładów, sieć dystrybucji i eksport.
- [ ] Wykup konkurencji, autonomiczne maszyny i własne odmiany ziemniaków.
