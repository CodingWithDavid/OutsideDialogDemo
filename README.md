# Trading desk with detachable panels

A Blazor WebAssembly (.NET 10) demo of a trading desk whose **Watchlist** and **Risk alerts** panels can be popped
out of the browser window, for example onto a second monitor. The alerts panel can stay on top of other apps.

All market data is simulated with fictional tickers. Nothing here is real market data or investment advice.

## Run it

```powershell
dotnet run --project src/TradingDesk.Web
```

Open the URL it prints in Chrome or Edge, then use **Pop out** on a panel.

```powershell
dotnet test
```

Requires the .NET 10 SDK (`global.json` allows any 10.0 feature band).

## Intent specification

This section is the source of truth for what the software must do. Review generated code against it, and change this
section first when the behavior should change.

### Purpose
A trader keeps order entry and positions in the main window and moves monitoring panels to another screen.

### Behaviors

| Id | Behavior |
|----|----------|
| B1 | The main window owns the market feed, positions, risk rules and alert log. Prices tick once per second and can be paused. |
| B2 | Pop out opens a panel in a separate OS window. The panel keeps updating at the same rate as when docked. |
| B3 | Auto mode opens Risk alerts in Picture-in-Picture (always on top) when the browser supports it, and falls back to a popup. The Watchlist opens as a popup. |
| B4 | Only one Picture-in-Picture window can exist at a time. Asking for a second one shows a message instead of replacing the first. |
| B5 | Popups can be placed on another monitor where the browser supports the Window Management API and the user grants permission. If not, the default position is used. |
| B6 | Closing a detached window, or pressing Dock back, returns the panel to the main page. |
| B7 | Clicking a symbol in a detached watchlist selects that symbol in the main window's order ticket. |
| B8 | Acknowledging an alert in a detached window acknowledges it everywhere. |
| B9 | A detached panel shows a visible warning when it has received no data for 5 seconds. |
| B10 | Closing or reloading the main window closes the detached windows. |
| B11 | If a popup is blocked or an API is missing, the user sees an explanation and the panel stays docked. |

### Risk rules (defaults in `RiskLimits`)

| Rule | Condition | Severity |
|------|-----------|----------|
| Limit warning | Gross exposure at or above 80% and below 100% of the $900,000 limit | Warning |
| Limit breach | Gross exposure at or above 100% of the limit | Critical |
| Concentration | One position is 40% or more of gross exposure | Warning |
| Price move | A symbol is 2.5% or more away from its open | Critical if held, otherwise Info |

An alert is raised when a condition becomes true and is not raised again until it has cleared. Price-move alerts
clear when the move falls below 1.5%.

### Out of scope
Real market data, real order routing, authentication, persistence, and mobile browsers.

## How it works

```
Main window (route /)                         Detached window (route /panel/{id})
┌──────────────────────────────┐              ┌───────────────────────────┐
│ PrimaryDeskState             │  snapshot    │ MirrorDeskState           │
│  market, positions, risk,    │ ───────────► │  shows latest snapshot    │
│  alert log                   │              │                           │
│                              │ ◄─────────── │  sends: hello, ack,       │
│ executes commands            │   commands   │         select symbol     │
└──────────────────────────────┘              └───────────────────────────┘
              BroadcastChannel "trading-desk" (same origin, JSON strings)
```

- Each browser window loads its own copy of the app, so a detached panel is **not** the same Blazor runtime as the main
  window. State is shared by messages, not by memory.
- The app decides which role a window plays from its URL (`ServiceCollectionExtensions`): `/panel/...` mirrors, anything
  else owns the desk.
- A popup navigates straight to `/panel/{id}`. A Picture-in-Picture window cannot navigate, so it hosts the same
  route in an iframe.
- All JavaScript interop passes JSON strings that are serialized with source-generated `System.Text.Json` contexts, so
  nothing depends on reflection and the app is safe to trim when published.

### Projects

| Project | Contents |
|---------|----------|
| `src/TradingDesk.Core` | Pure C#: quotes, positions, risk engine, alert log, message contract. No Blazor dependencies. |
| `src/TradingDesk.Web` | Blazor WebAssembly app: components, desk services, JS interop modules. |
| `tests/TradingDesk.Tests` | xUnit tests for everything in Core. |

## Responsible use of AI-generated code

This code was generated with AI assistance. Treat it like code from a new contributor: it needs review, not trust.

**Where the tests give evidence**
- Position cost basis, exposure maths, risk-rule thresholds and re-arming, alert acknowledgement and the message JSON
  round trip are covered by `tests/`. If you change a rule, change the intent table and the tests in the same commit.

**What is not covered by automated tests, so review by hand**
- Browser behavior: popups, Picture-in-Picture, multi-monitor placement and window-closed detection (`windowHost.js`).
- Component rendering and the cross-window message flow (`PrimaryDeskState`, `MirrorDeskState`, Razor components).
- Cross-browser behavior. Picture-in-Picture and multi-monitor support differ by browser and version.

**Review checklist**
1. Every message from another window is untrusted input. `BroadcastDeskChannel` ignores anything that fails to parse,
   and `PrimaryDeskState` validates symbols and values before acting. Keep that when adding message types.
2. The channel is same-origin only. Do not move this to `postMessage` with a `"*"` target.
3. Real trading data needs authentication, authorization and an audit trail of who acknowledged which alert. None of
   that exists here.
4. Logging out or a session timeout must close detached windows, or sensitive data stays on screen.
5. Add a test for every new behavior row in the intent table before accepting generated implementation code.

## Known limitations

- Only one Picture-in-Picture window can be open, so Auto mode shows alerts in Picture-in-Picture and the watchlist
  in a popup.
- Reloading the main window while panels are open closes them (by design, B10). If the main window is closed by other
  means, the panels show the warning from B9 until it returns.
- Safari has no Document Picture-in-Picture, so it falls back to popups.
- Serving the app from a sub-path needs `<base href>` in `wwwroot/index.html` changed to match. Deep links such as
  `/panel/alerts` need the host to fall back to `index.html`, which `dotnet run` does.
