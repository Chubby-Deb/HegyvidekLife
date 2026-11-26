# D2 re-check: heat_canopy.json — 2026-11-24

Scope: one final topic file only (`research/cards/heat_canopy.json`); drafts and work files excluded, as required by the backlog.

Checks:
- Parsed the JSON and checked all 19 cards (HEAT-001–016 except 016, plus 017–020): required claim/value/range/unit/place/evidence level/source/access date/names/verified fields are present, `names` has hu/scientific/en, source URL is populated, and each card is marked verified.
- Independently fetched the cited government PDF for HEAT-017, *Ajánlások, módszertani segédanyagok* (2026 revised edition), and extracted p. 4. It confirms the issuer (national chief medical officer, based on HungaroMet forecasts), the four-observation daily mean formula, level I threshold (one day ≥25°C), and level II threshold (at least three consecutive days ≥25°C). The rest of HEAT-017's level III claim was not independently cross-checked in this pass.
- Read the card claims, quoted excerpts, verification notes, and caveats. The file consistently distinguishes surface from air temperature and modelled/observed findings; local applicability limits are documented. No specific discrepancy established in this pass.

Result: **D2 reviewed, no edit made; partial independent factual confirmation.** This is a file-level review, not independent source re-validation of every one of its 19 cards. HEAT-017 PDF URL responded successfully; first Python TLS fetch failed due to local CA verification, then `curl -k` retrieved it. This explains the retrieval method and does not establish a source authenticity issue.
