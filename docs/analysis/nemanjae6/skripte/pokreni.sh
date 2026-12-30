#!/bin/bash
# Pokretanje iz direktorijuma backend, posle mutanti.js i prevođenja projekta Exploration.Tests:
#   bash pokreni.sh <broj greške, 0 = bez greške> <naziv dela> <filter testova>
# Svako pokretanje ima svoju bazu, pa više njih može da radi istovremeno. Baze explorer-analiza-* se posle brišu ručno.
export MUTANT=$1
export EXPLORER_TEST_DATABASE="Host=localhost;Port=5432;Database=explorer-analiza-$1-$2;Username=postgres;Password=admin;Maximum Pool Size=10"
dotnet vstest Modules/Exploration/Exploration.Tests/bin/Debug/net10.0/Exploration.Tests.dll --TestCaseFilter:"$3"
