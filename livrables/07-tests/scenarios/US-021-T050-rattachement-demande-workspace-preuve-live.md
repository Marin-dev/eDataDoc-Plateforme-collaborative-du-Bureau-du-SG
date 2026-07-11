# Preuve L3/HTTP - T-050 : cablage creation demande -> compteur workspace (BC-03 -> BC-02)
Host: http://localhost:5099 (NonProduction, profil simule par defaut P03/DSG - aucun cookie)
Date run: 2026-07-06 17:08:43Z

## 1) Etat initial (seed reordonne) - GET /api/v1/missions/MIS-DEMO-01
   status=Executed  isEmpty=False  inputRequestCount=3

## 2) POST /api/v1/input-requests { missionId=MIS-DEMO-01 } (scenario nominal 'note ey 1')
   -> 200 OK  requestId=REQ-0006
   GET workspace apres : inputRequestCount=4 (attendu 4)
   => PASS : compteur incremente 3 -> 4, zone 'Demandes d'inputs' NON vide

## 3) Cas negatif - POST sans missionId (demande hors mission) : 200 + aucun update workspace parasite
   -> 200 OK  requestId=REQ-0007 (cree, sans mission)
   GET MIS-DEMO-01 inchangee : inputRequestCount=4 (attendu 4)
   => PASS : aucune ecriture BC-02 parasite (no-op gracieux)
