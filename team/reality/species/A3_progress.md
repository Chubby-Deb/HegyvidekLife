# A3 species cards — progress (resume file)

Output: team/reality/species/street_species_cards.json
Started 2026-11-24.

## Reusable existing card ids (research/cards/)
- HEAT-006 (light transmission: Celtis occidentalis, Tilia cordata, Styphnolobium, Aesculus; Szeged, L4)
- HEAT-007 (shade under Styphnolobium: PET -9.3 °C; Szeged, L4)
- HEAT-014 (Tilia tomentosa, Acer platanoides, Fraxinus excelsior photosynthesis; Budapest, L2)
- HEAT-019 (drought sensitivity: Tilia cordata sensitive, Robinia resistant, Aesculus; L5)
- FLORA-010, FLORA-011, FLORA-023, FLORA-025, FLORA-027 (Robinia status/impacts)
- INSECT-006, INSECT-019, INSECT-021, INSECT-022 (Cameraria ohridella on Aesculus)
- MIN-012 (district street-tree species), MIN-013/014 (unverified Böszörményi news)

## Status per species
(updated as work proceeds)

## Session notes (2026-11-24/25)
- scite MCP tools UNAVAILABLE (paid plan required). Verification uses OpenAlex/Crossref API (curl, abstracts), PubMed, WebFetch of publisher/official pages.
- Legal status verified: 408/2016 (XII.13.) Korm. rendelet has NO national species list (njt fetched). The "269" decree is 269/2007 (X.18.) Korm. rendelet (Natura 2000 gyepterületek), annex lists woody invasive/site-alien species: akác Robinia pseudo-acacia, amerikai kőris Fraxinus americana, bálványfa, keskenylevelű ezüstfa, fekete/erdei fenyő, gyalogakác, kései meggy, zöld juhar. Celtis occidentalis, F. pennsylvanica NOT in it. Robinia not on EU Union list -> reuse FLORA-025.
- Gemini DOI for Aceria fraxiniflora wrong: correct = 10.17164/ek.2022.08 (HU) and 10.1007/s10493-023-00849-5 (host = Fraxinus pennsylvanica, F. americana).
- Candidates: Rahman et al. 2019 Urban Ecosyst 22:683 (10.1007/s11252-019-00853-x) Robinia vs Tilia cordata cooling, Munich (abstract not yet read); Vinnes et al. 2022 Ecol Entomol 47:855 (10.1111/een.13175) bumblebee deaths under linden = starvation, not toxic nectar (abstract read, verified); Jacquemart et al. 2018 Apidologie 49:538 (10.1007/s13592-018-0581-3) to read.

## 2026-11-25 HL · Reality & species took over
- DONE: street_species_cards.json v1, 6 species (ROB, TIL, STY, FRA, AES, POP) + new cards SPC-001..005 (verified: Hegyvidék újság 2022 locust quote; 269/2007 annex via njt; WCVP status via GBIF API; Aceria abstract; Vinnes abstract).
- POWO blocked by Cloudflare -> GBIF species API used for WCVP distribution.
- NEXT: free reviewer on the file -> fixes -> A4 hover_text_hu.json (+_en).
- 2026-11-25: reviewer pass done (20 OK / 2 FIX applied). NEXT: A4.
- 2026-11-25: A3 + SP-CAM added. **A3 v1 FINISHED** (7 entries). Remaining A1/A2 taxa (Acer, Celtis, Rosa, Brassicaceae, Euonymus, fauna) not carded: no verified functions yet.
- 2026-11-25: **A4 FINISHED**: hover_text_hu.json + hover_text_en.json (7 species + unknown_street_tree), all ≤60 words, reviewer pass applied.
