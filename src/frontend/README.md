# Frontend

Angular 22 SPA: standalone components, signals, Tailwind v4 and [spartan/ui](https://www.spartan.ng).

```bash
npm ci
npm start                        # http://localhost:4200; proxies /api to http://localhost:5000
npm run lint                     # angular-eslint
npm run build                    # outputs to ../backend/src/Web.Api/wwwroot
npm test -- --watch=false        # Vitest
```

`/ui-kit` shows the design tokens and components. Switch between the light and dark theme at the top.

## Core services

`src/app/core` holds what every screen uses:

- `api/`: `ApiClient` (paths relative to `/api`, failures as `ApiError`) and the DTOs of `docs/API.md` in `models.ts`. Update the models when the contract changes.
- `auth/`: `AuthService` (the `me` signal), the `authGuard`, `onboardingGuard` and `permissionGuard(permission)` route guards, and the interceptor that opens the login page on a 401.
- `session/`: `SessionStore`, the theme, active role and selected campaign id kept in localStorage.
- `campaign/`: `CampaignContextService`, the current campaign.
- `i18n/labels.ts`: the Ukrainian label and badge variant of every enum value.
- `testing/`: fixtures for specs.

## Styling

- `src/styles.scss` holds the design tokens as CSS variables: `:root` is light, `.dark` is dark. Use them through Tailwind classes (`bg-primary-soft`, `text-success`, `font-display`), not as raw colors.
- The dark theme is on when `<html>` has the `dark` class. Change it with `SessionStore.setTheme`.

## spartan/ui components

Components are in `src/app/ui/<name>` and imported from `@spartan-ng/helm/<name>`. We own this code and have adapted some of it to the design, so don't regenerate an existing component without reviewing the diff.

To add a component, install the CLI temporarily. It isn't a dependency because it brings in Nx:

```bash
npm i --no-save @spartan-ng/cli@1
npx ng g @spartan-ng/cli:ui <name>
npm ci
```

`components.json` configures the CLI. It skips components already listed in the `paths` of `tsconfig.json`, so keep those entries explicit.
