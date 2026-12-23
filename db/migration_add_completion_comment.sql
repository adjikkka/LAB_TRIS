-- Выполнить один раз в существующей учебной базе данных.
ALTER TABLE tickets ADD COLUMN IF NOT EXISTS completion_comment varchar(500);
