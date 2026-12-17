CREATE TABLE IF NOT EXISTS proyek (
    id_proyek integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nama_proyek varchar(120) NOT NULL CHECK (length(trim(nama_proyek)) > 0)
);

CREATE TABLE IF NOT EXISTS developer (
    id_developer integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nama_developer varchar(120) NOT NULL CHECK (length(trim(nama_developer)) > 0),
    id_proyek integer NOT NULL REFERENCES proyek(id_proyek) ON DELETE RESTRICT,
    status_kontrak text NOT NULL CHECK (status_kontrak IN ('full time', 'freelance')),
    fitur_selesai integer NOT NULL CHECK (fitur_selesai BETWEEN 0 AND 1000000),
    jumlah_bug integer NOT NULL CHECK (jumlah_bug BETWEEN 0 AND 1000000)
);
