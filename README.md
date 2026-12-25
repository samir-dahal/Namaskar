# Namaskar

**A new photo of Nepal in every new tab, with today's Nepali date, festivals and weather.**

[**Add to Chrome**](https://chromewebstore.google.com/detail/mikgnlcidggkkkpjcjngihcgelmfgjim) (also installs in Edge and other Chromium browsers)

![Namaskar new tab page showing the Himalayas, the date Poush 10, 2083, and the weather in Kathmandu](screenshots/new-tab.jpg)

Whether you're Nepali and living abroad, learning about Nepal, or just love the Himalayas, Namaskar keeps the country's calendar and landscapes close by.

## Features

- **A new photo every day** of Nepal's mountains, valleys and temples, with credit to the photographer
- **Today's Bikram Sambat date**, tithi, festivals and public holidays
- **Next public holiday**, with the number of days to go
- **Full Nepali calendar**, with Saturdays and public holidays in red and events for each day
- **Today's date on the toolbar icon**, visible from any tab
- **Weather for your town or village**, found by name or by coordinates
- **English or Nepali** dates, events and calendar
- **Works offline** with the last saved data
- **No account, tracking or ads**

## Screenshots

| Nepali calendar | In Nepali |
| --- | --- |
| ![Calendar panel open on Poush 2083](screenshots/calendar.jpg) | ![The same page with dates and calendar in Nepali](screenshots/nepali.jpg) |

| First-time setup | Settings |
| --- | --- |
| ![Setup panel asking for a name, weather location and language](screenshots/setup.jpg) | ![Settings page with the place search open](screenshots/settings.jpg) |

## Privacy

Your name, settings and location are saved in your browser. Only two things you enter are sent anywhere, both to [Open-Meteo](https://open-meteo.com): your coordinates, to get the weather, and the text you type when searching for a place. Read the full [privacy policy](https://namaskar.runasp.net/privacy-policy).

## Development

| Folder | What it is |
| --- | --- |
| `extension/` | The browser extension, built with [WXT](https://wxt.dev), React and TypeScript |
| `Namaskar.Api/` | The API for dates, events and photos, built with ASP.NET Core and [NepDate](https://www.nuget.org/packages/NepDate) |

You need Node.js 22.18 or later, the .NET 10 SDK, and a free [Pexels API key](https://www.pexels.com/api/).

### 1. Run the API

Copy `Namaskar.Api/appsettings.Example.json` to `Namaskar.Api/appsettings.json` and add your Pexels key. The Gemini key is optional: it picks more varied photo searches, and without it the API uses the built-in list. Git ignores this file, so your keys stay out of the repository.

```sh
dotnet run --project Namaskar.Api --launch-profile http
```

The API runs at `http://localhost:5055`.

### 2. Run the extension

Copy `extension/.env.example` to `extension/.env`, then:

```sh
cd extension
npm install
npm run dev
```

This opens Edge with the extension loaded, and reloads it as you edit. If Edge is installed somewhere else, change the path in `extension/web-ext.config.ts`. For Firefox, use `npm run dev:firefox`.

### Other commands

Run these in `extension/`:

| Command | What it does |
| --- | --- |
| `npm test` | Runs the unit tests |
| `npm run typecheck` | Checks the TypeScript types |
| `npm run build` | Builds for Chrome and Edge into `.output/chrome-mv3` |
| `npm run zip` | Packages the build for the Chrome Web Store |

Production builds read the API address from `extension/.env.production`, which uses the same format as `.env`.

### API endpoints

| Endpoint | Returns |
| --- | --- |
| `GET /v1/daily` | Today's Nepali date, tithi, events and photo |
| `GET /v1/calendar` | The current month and the next 12, with events |
| `GET /health` | Whether the API is running |

## Credits

Photos come from [Pexels](https://www.pexels.com), and the photographer is credited on each new tab. The photo in these screenshots is by [Robert Stokoe](https://www.pexels.com/@robert-stokoe-105922). Weather and place search are by [Open-Meteo](https://open-meteo.com).
