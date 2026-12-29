# SQLite, vendored

`sqlite3.c` and `sqlite3.h` are the SQLite 3.49.1 amalgamation (Fossil
check-in 873d4e274b4988d260ba8354a9718324a1c2), vendored into this
repository from the ericsink/cb repository at commit
cd2922b8867e4360f0976601414bd24a3ad613d8 (the "sqlite3-upstream" tree
this repository used to take as a submodule). SQLite is public domain;
the amalgamation header in `sqlite3.c` carries the notice.

The root `meson.build` compiles `sqlite3.c` into the `e_sqlite3`
shared library the Lua `SQL` library loads through SQLitePCLRaw - the
same source and the same compile flags as the submodule build had.
Only these two files were ever needed; the rest of that submodule
(prebuilt binaries for every platform, SQLCipher variants) is not
here. To update SQLite, replace both files with the same pair from a
newer amalgamation and say so in the commit.
