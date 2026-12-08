# Lesson 1 implementation and verification record

This record tracks the first MVC vertical slice. Verification results are left pending until the corresponding commands and browser checks are actually performed.

| Requirement / reference | Implementation | Verification evidence | Status |
| --- | --- | --- | --- |
| SRS §§3.1–3.2: ASP.NET Core MVC, Razor, server-rendered pages, project-owned HTML/CSS, Git, automated verification | `src/CampusEvents`, `wwwroot/css/site.css`, `tests/CampusEvents.Tests`, `.gitignore` | Build/test results pending; inspect the staged diff before committing | PARTIAL — broader SRS scope remains |
| SRS §9.2: browser request returns server-rendered HTML | `GET /Events` → `EventsController.Index()` → `Views/Events/Index.cshtml` | Browser Network response status and content type pending | IMPLEMENTED — UNVERIFIED |
| Lesson 1 title contract | Controller supplies `Student Research Showcase`; View renders its string model | xUnit test authored; execution pending | IMPLEMENTED — UNVERIFIED |
| Lesson 1 navigation and responsive styling | Shared layout links Home, Events, Privacy; local CSS has visible focus and narrow-width wrapping | Browser navigation, keyboard, and narrow viewport checks pending | IMPLEMENTED — UNVERIFIED |

## Manual checks to record

| Scenario | Expected result | Observed result / date |
| --- | --- | --- |
| Home page | Shared header, navigation, main content, and footer render | Pending |
| Events route | `/Events` displays `Student Research Showcase` and `Student Center` | Pending |
| HTML response | Browser receives a successful HTML document | Pending |
| Stylesheet | `/css/site.css` loads and styles the shared layout | Pending |
| Navigation | Home → Events → Privacy → Home reaches each page | Pending |
| Keyboard | Links work with Tab, Shift+Tab, and Enter; focus is visible | Pending |
| Narrow viewport | Content remains readable without horizontal scrolling | Pending |
| Diagnostic trace | Events action logs its request message | Pending |
