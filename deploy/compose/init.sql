\getenv service AF_SERVICE
\getenv engine AF_ENGINE
\getenv installation AF_ID
CREATE ROLE fixture_service LOGIN PASSWORD :'service';
CREATE ROLE engine LOGIN CREATEDB PASSWORD :'engine';
REVOKE ALL ON DATABASE agentforge_fictional FROM PUBLIC;
GRANT CONNECT ON DATABASE agentforge_fictional TO fixture_service;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
CREATE TABLE installation (id uuid PRIMARY KEY, kind text NOT NULL);
INSERT INTO installation VALUES (:'installation', 'fictional');
GRANT SELECT ON installation TO fixture_service;
