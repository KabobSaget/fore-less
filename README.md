<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-dark.svg">
  <img alt="Fore Less" src="docs/brand/logo-light.svg" width="380">
</picture>

**Less green for more greens.** Fore Less helps everyday golfers find public courses by state and ZIP code, see green fees copied from official rate sheets, jump straight to each course's rates and tee time pages, and keep a scorecard of the cheapest rates they find.

Built with **C# and HTML** (Blazor WebAssembly on .NET 10) and hosted free on **GitHub Pages** at https://foreless.pixelpeaktools.com. It works in desktop browsers and on iPad, Android tablets, iPhone and Android phones, and can be added to a home screen like an app.

## What's on the course

| Page | What it does |
| --- | --- |
| **Clubhouse** | Search by state, ZIP code, or both. Lists public courses (closest first with a ZIP code). Each course card shows its town (or the nearest mapped town when the map has no address), green fees we've checked on an official rate sheet, **Rates & green fees**, **Tee times**, **Specials** and a membership button (each opens the matching page on the course's own website), any course specials we've checked, directions, and **Log rate**. |
| **Pro Shop Specials** | Deals that come from the courses themselves: twilight, resident cards, senior, junior and military rates, weekday and 9-hole rates, and email or loyalty offers, plus a list of course specials checked on official course websites. |
| **Booking Sites** | Third-party tee time sites (GolfNow, TeeOff, GolfPass, Supreme Golf, Chronogolf, Golf18 Network), kept separate from course rates. Links only: their prices, tee times and deals are not shown without their permission. |
| **My Scorecard** | Log the rates you find. Fore Less ranks them by price per hole (so 9- and 18-hole rates compare fairly), stars your low card, and exports to CSV. Saved only in your browser. |
| **Caddie Notes** | Data sources, accuracy notes and privacy. |
| **Add to home screen** | On iPhone or iPad: Safari → Share → Add to Home Screen. On Android: Chrome menu → Install app (or Add to Home screen). |

## Data sources

| Data | Source | Link |
| --- | --- | --- |
| Golf courses | OpenStreetMap (`leisure=golf_course`), queried live with the Overpass API. Four public servers are tried in turn: overpass-api.de, overpass.private.coffee, overpass.openstreetmap.fr and maps.mail.ru. © OpenStreetMap contributors, ODbL. | https://wiki.openstreetmap.org/wiki/Tag:leisure%3Dgolf_course · https://wiki.openstreetmap.org/wiki/Overpass_API |
| Course websites | The `website` tag on each OpenStreetMap course. When it's missing, the button searches the web for the course's site. | https://wiki.openstreetmap.org/wiki/Key:website |
| ZIP code → city, state, coordinates | Zippopotam.us (free, no key), with OpenStreetMap Nominatim as a backup used only when Zippopotam.us fails (one request per search, results cached, per its usage policy) | https://docs.zippopotam.us/docs/getting-started/ · https://operations.osmfoundation.org/policies/nominatim/ |
| Green fees (City of San Diego: Balboa Park, Torrey Pines North and South, Mission Bay; 2026 and 2027 sheets) | The operator's official rate sheets, copied by hand | https://www.sandiego.gov/park-and-recreation/golf · https://www.sandiego.gov/torrey-pines/course-fees |
| Green fees and specials, Georgia (City of Atlanta: Chastain Park, Browns Mill, Alfred "Tup" Holmes, Candler Park; Georgia State Parks: Arrowhead Pointe, Highland Walk, Brazell's Creek, Meadow Links, The Creek, The Lakes; Jekyll Island Golf Club; The Patch in Augusta; Bacon Park in Savannah) | Each operator's official rates page, copied by hand | https://www.cityofatlantagolf.com/rates/ · https://gastateparks.org/Golfing · https://www.jekyllisland.com/activities/golf/rates-instruction/rates-passes/ · https://www.golfthepatch.com/golf-rates-and-policies/ · https://www.baconparkgolf.com/rates-fees/ |
| Green fees and specials, Los Angeles (City of Los Angeles: Rancho Park, Rancho Park 3-Par, Wilson and Harding in Griffith Park, Encino and Balboa in Sepulveda, Hansen Dam, Woodley Lakes, Harbor Park, Roosevelt, Penmar, Los Feliz 3-Par) | The city's official green fees and Player Card pages, copied by hand | https://golf.lacity.gov/rates/ · https://golf.lacity.gov/golf_player_card_information/ |
| Course specials (example: City of San Diego courses) | The operator's official website | https://www.sandiego.gov/park-and-recreation/golf |
| Rates, tee time and membership pages for other courses | DuckDuckGo's "\\" first-result search, limited to the course's own website (`\site:example.com green fees rates`) | https://duckduckgo.com/duckduckgo-help-pages/results/syntax |
| Booking sites | Each company's own website | https://www.golfnow.com · https://www.teeoff.com · https://golfnow.com/memberships/golfpass · https://supremegolf.com · https://www.chronogolf.com · https://www.golf18network.com |
| GolfNow partnerships (listings, API integrations) | GolfNow | https://golfnow.com/business-partnership |

### Why rates come from the course, and booking sites are separate

Only the course knows its current price for certain. Fore Less shows green fees only when they were copied from the course's official rate sheet (with the effective date, the sheet link and the date checked), and sends golfers straight to each course's own rates, tee time and membership pages for everything else.

Third-party booking sites are businesses with their own prices and deals. Showing those inside Fore Less needs each company's permission (a partner, affiliate or API agreement), so they live on their own **Booking Sites** tab with links to their sites. GolfNow, which also runs TeeOff and GolfPass, takes partnership requests at the link above.

## Deploy to GitHub Pages

1. Push to the `main` branch through a pull request (see **Branch protection** below).
2. In **Settings → Pages**, the **Source** is **GitHub Actions**.
3. The workflow builds, validates the JSON data, publishes, sets the base path, versions the CSS and JS links, copies `index.html` to `404.html` so deep links work, and adds `.nojekyll` so GitHub serves the `_framework` folder.
4. The site uses the custom subdomain `foreless.pixelpeaktools.com` (a `CNAME` DNS record pointing to `kabobsaget.github.io`) with **Enforce HTTPS** on, and the repository variable `BASE_PATH` set to `/`.

## Branch protection

The **Protect main** ruleset on the default branch:

- blocks force pushes,
- blocks deleting the branch,
- requires the **build** check to pass before changes reach `main`.

So make changes on a branch, open a pull request, wait for **build** to pass, then merge.

## Run it locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then:

```bash
cd src/ForeLess
dotnet run
```

Open the address it prints (usually `http://localhost:5000` or similar).

## Update the data

- **Course specials:** `src/ForeLess/wwwroot/data/course-specials.json`. Each entry has `operator`, `state` (two letters), `courseNames` (words matched against course names), `specials` (short descriptions, no prices), `ratesUrl`, `sourceUrl` and `lastVerified` (YYYY-MM-DD). Only add specials published on the course's or operator's own website.
- **Green fees:** `src/ForeLess/wwwroot/data/course-rates.json`. Each entry has `name`, `state`, `match` (text that must appear in the mapped course name), `exclude` (text that rules a course out), `operator`, `ratesUrl`, `teeTimesUrl`, `membershipUrl`, `membershipLabel`, `sourceUrl`, `lastVerified` and `sheets`. Each sheet has `title`, `effective` (YYYY-MM-DD, or empty when the course doesn't publish one), `pdfUrl`, `columns`, `rows` (`label` and one price per column, `null` where the sheet has none), `fees` and `notes`. The app shows the sheet in effect today and offers the next one once it's published. Copy prices only from the course's or operator's own rate sheet.
- **Booking sites:** `src/ForeLess/wwwroot/data/vendors.json`. Each entry has `name`, `owner`, `kind`, `summary`, `url`, `searchDomain`, `partnerUrl` and `lastVerified`. Don't add a vendor's prices or deals unless you have its permission.

The build checks that these files are valid JSON.

## Turn on a live tee sheet (optional, needs a partner agreement)

API keys must never go in this static site, because anyone can read its files. Instead:

1. Get approval from a booking company's partner program (for example GolfNow's, linked above).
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
4. Put the back end's URL in `src/ForeLess/wwwroot/appsettings.json` under `LiveRates:Endpoint`. The live tee sheet then appears on the **Booking Sites** tab after a ZIP code search.

## Project layout

```
src/ForeLess/
  Models/Models.cs           Course, Vendor, CourseSpecial, RateEntry, TeeTimeOffer, US states, formatting
  Services/GeoService.cs     ZIP lookup (Zippopotam.us, Nominatim backup) and distance math
  Services/CourseService.cs  Course search (OpenStreetMap / Overpass)
  Services/AppServices.cs    Data files, scorecard storage, live rates, links
  Pages/                     Clubhouse (Home), Specials, Booking Sites, Scorecard, Caddie Notes, Not Found
  Layout/                    Header, course photo, logo mark and icons
  wwwroot/                   index.html, CSS, JS helper, app icons, manifest, data files, appsettings.json
  wwwroot/images/            Course photos (hero, hero-mobile, background, feature) and the social preview
docs/brand/                  Logo (light and dark), mark, GitHub social preview image
.github/workflows/deploy.yml Build check on pull requests; build and deploy on main
.github/dependabot.yml       Weekly NuGet, .NET SDK and GitHub Actions updates (stays on .NET 10)
global.json                  .NET SDK version (10.0.x)
```

## Brand

- **Name and tagline:** Fore Less · "Less green for more greens."
- **Mark:** a golf ball on a tee, logo green `#65a34b` on navy `#18212a` (the app icon). Files: [`docs/brand/`](docs/brand/).
- **Icons:** `search`, `price`, `pin`, `compare`, `calendar` and `golf` in `Layout/Icon.razor` come from the Fore Less icon set (24 × 24, 1.7 stroke).
- **Photos:** `wwwroot/images/` (hero 1600 × 900, mobile hero 720 × 720, background 960 × 540, feature 1200 × 675, social preview 1200 × 630).
- **GitHub social preview:** upload `docs/brand/github-social-preview.jpg` (1280 × 640) on GitHub under **Settings → General → Social preview → Edit → Upload an image**.

## Community

Please read the [Code of Conduct](CODE_OF_CONDUCT.md). Report security issues privately as described in [SECURITY.md](SECURITY.md). Bugs and ideas are welcome in [Issues](https://github.com/KabobSaget/fore-less/issues).

## Disclaimer

Fore Less is an independent project and isn't affiliated with any golf course or with GolfNow, TeeOff, GolfPass, Supreme Golf, Chronogolf (Lightspeed) or Golf18 Network. Prices and specials change often; always confirm the final price, fees and cancellation rules with the course before you book.

## License

[MIT](LICENSE)
