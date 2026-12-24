# Potato Empire • zasady pracy

- Projekt to jednoosobowa gra FPP na PC w Unity 2022.3 LTS, C# i URP. Język gry to polski.
- Przed zmianami przeczytaj GAME_DESIGN.md i ROADMAP.md. Zaktualizuj oba po zmianie mechanik.
- Zachowaj grywalną drogę od pierwszej grządki do sprzedaży. Nowe urządzenie musi mieć model, koszt, efekt w symulacji i działającą interakcję. Nie dodawaj pustych przycisków.
- Assets/Potato/Core zawiera reguły i zapisywalny stan niezależne od silnika. Dane produktów, maszyn i receptur trzymaj w Assets/Potato/Data. Widok w World odtwarza stan, sterowanie i HUD są w Player.
- Obsługuj polecenia gracza i pracownika tymi samymi regułami. Przy pełnym buforze zatrzymaj dopływ. Nigdy nie usuwaj partii w trakcie transferu lub wymiany maszyny.
- Nie zapisuj referencji do obiektów Unity. Przy zmianach formatu dodaj migrację i test starego zapisu. Zachowuj poprzednią kopię.
- Nie twórz materiałów, siatek ani modeli w każdej klatce. Używaj puli produktów i prostych colliderów. Testuj także przy wyłączonej automatyzacji.
- Zachowuj pliki .meta. Nie dodawaj Library, Temp, Logs, UserSettings ani buildów.
- Uruchom testy opisane w README, sprawdź start sceny Farma, interakcje i ponowne wczytanie. Opisz osobno testy wykonane i pozostające do wykonania.
