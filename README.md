# ⛳ Fore Less

**Play more. Play *for* less.** Fore Less helps everyday golfers find public courses by state and ZIP code, compare each course's tee time rates across the big booking sites, and keep a scorecard of the cheapest rates they find.

Built with **C# and HTML** (Blazor WebAssembly on .NET 10) and hosted free on **GitHub Pages** at https://foreless.pixelpeaktools.com. It works in desktop browsers and on iPad, Android tablets, iPhone and Android phones, and can be added to a home screen like an app.

## What's on the course

| Page | What it does |
| --- | --- |
| **Clubhouse** | Search by state, ZIP code, or both. Lists public courses (closest first with a ZIP code), with one-tap links to each course on GolfNow, TeeOff, Supreme Golf and Chronogolf, plus the course website and directions. |
| **Pro Shop Deals** | Hand-checked deal programs and specials: GolfNow Hot Deals, TeeOff DEAL Times and promo codes, Supreme Golf comparison, GolfPass membership, booking direct on Chronogolf, and pro-shop specials. Each card shows the date it was last checked. |
| **My Scorecard** | Log the rates you find. Fore Less ranks them by price per hole (so 9- and 18-hole rates compare fairly), stars your low card, and exports to CSV. Saved only in your browser. |
| **Caddie Notes** | Data sources, accuracy notes and privacy. |
| **Add to home screen** | On iPhone or iPad: Safari → Share → Add to Home Screen. On Android: Chrome menu → Install app (or Add to Home screen). |
| **Live tee sheet** *(optional)* | Shows live tee times once you connect an approved rates back end (see below). |

## Data sources

| Data | Source | Link |
| --- | --- | --- |
| Golf courses | OpenStreetMap (`leisure=golf_course`), queried live with the Overpass API. Four public servers are tried in turn: overpass-api.de, overpass.private.coffee, overpass.openstreetmap.fr and maps.mail.ru. © OpenStreetMap contributors, ODbL. | https://wiki.openstreetmap.org/wiki/Tag:leisure%3Dgolf_course · https://wiki.openstreetmap.org/wiki/Overpass_API |
| ZIP code → city, state, coordinates | Zippopotam.us (free, no key), with OpenStreetMap Nominatim as a backup used only when Zippopotam.us fails (one request per search, results cached, per its usage policy) | https://docs.zippopotam.us/docs/getting-started/ · https://operations.osmfoundation.org/policies/nominatim/ |
| GolfNow Hot Deals | GolfNow | https://www.golfnow.com/hotdeals |
| TeeOff DEAL Times, promo codes, FAQ | TeeOff | https://www.teeoff.com/deal-times/search · https://www.teeoff.com/tee-times/promo-codes-and-offers · https://blog.teeoff.com/faqs/ |
| Supreme Golf (compares GolfNow, TeeOff, Golf18 Network and others) | Supreme Golf App Store listing | https://apps.apple.com/app/id909762897 |
| GolfPass membership benefits | GolfNow | https://golfnow.com/memberships/golfpass |
| Chronogolf by Lightspeed | App Store listing | https://apps.apple.com/us/app/id1268751136 |
| GolfNow Affiliate API (live rates, partner approval required) | GolfNow partnerships | https://golfnow.com/business-partnership |
| TeeOff partner and API program | TeeOff | https://www.teeoff.com/business-partnership |

### Why there's no scraping

Tee time sellers don't offer a free, open price feed. The GolfNow and TeeOff terms of service license their content for personal, non-commercial use, and GolfNow's Affiliate API needs an approved partnership. So Fore Less links golfers straight to each seller's live page for the course instead of copying prices. Once you're approved as a partner, the **Live tee sheet** can show real prices legally.

## Deploy to GitHub Pages

1. Create the repository **KabobSaget/fore-less** and push this folder to the `main` branch.
2. In **Settings → Pages**, set **Source** to **GitHub Actions**.
3. Push to `main` (or run the workflow by hand from the **Actions** tab). The site goes live at `https://kabobsaget.github.io/fore-less/`.
4. **Custom subdomain** (for example `foreless.pixelpeaktools.com`): add it under **Settings → Pages → Custom domain**, add a `CNAME` DNS record pointing to `kabobsaget.github.io`, then add a repository variable named `BASE_PATH` with the value `/` (**Settings → Secrets and variables → Actions → Variables**).

The workflow builds, validates the JSON data, publishes, sets the base path, copies `index.html` to `404.html` so deep links work, and adds `.nojekyll` so GitHub serves the `_framework` folder.

## Run it locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then:

```bash
cd src/ForeLess
dotnet run
```

Open the address it prints (usually `http://localhost:5000` or similar).

## Update the deals

Edit `src/ForeLess/wwwroot/data/deals.json`. Each deal has a `name`, `provider`, `kind`, `summary`, `howToSave`, `fees`, `url`, `sourceUrl`, `lastVerified` (YYYY-MM-DD) and `tags`. The build checks that the file is valid JSON.

## Turn on the Live tee sheet (optional)

API keys must never go in this static site, because anyone can read its files. Instead:

1. Apply for the GolfNow Affiliate API or a TeeOff partnership (links above).
2. Run a small back end (a Cloudflare Worker works well) that keeps your keys secret, calls the partner API, and answers:

   `GET {endpoint}?lat=32.71570&lon=-117.16110&radiusMiles=25&date=2026-12-12`

   with a JSON array like:

   ```json
   [
     {
       "courseName": "Example Muni",
       "teeTime": "2026-12-12T15:10:00",
       "pricePerPlayer": 39.00,
       "holes": 18,
       "maxPlayers": 4,
       "isDeal": true,
       "provider": "GolfNow",
       "bookingUrl": "https://www.golfnow.com/..."
     }
   ]
   ```

3. Allow your Pages site's origin in the back end's CORS settings.
4. Put the back end's URL in `src/ForeLess/wwwroot/appsettings.json` under `LiveRates:Endpoint`.

## Project layout

```
src/ForeLess/
  Models/Models.cs           Course, Deal, RateEntry, TeeTimeOffer, US states, formatting
  Services/GeoService.cs     ZIP lookup (Zippopotam.us) and distance math
  Services/CourseService.cs  Course search (OpenStreetMap / Overpass)
  Services/AppServices.cs    Deals, scorecard storage, live rates, links
  Pages/                     Clubhouse (Home), Deals, Scorecard, Caddie Notes, Not Found
  Layout/                    Header, course scene, logo and icons
  wwwroot/                   index.html, CSS, JS helper, app icons, manifest, deals.json, appsettings.json
.github/workflows/deploy.yml Build and deploy to GitHub Pages
.github/dependabot.yml       Weekly NuGet, .NET SDK and GitHub Actions updates (stays on .NET 10)
global.json                  .NET SDK version (10.0.x)
```

## Community

Please read the [Code of Conduct](CODE_OF_CONDUCT.md). Report security issues privately as described in [SECURITY.md](SECURITY.md). Bugs and ideas are welcome in [Issues](https://github.com/KabobSaget/fore-less/issues).

## Disclaimer

Fore Less is an independent project and isn't affiliated with GolfNow, TeeOff, GolfPass, Supreme Golf or Lightspeed. Prices and deals change often; always confirm the final price, fees and cancellation rules before you book.

## License

[MIT](LICENSE)
