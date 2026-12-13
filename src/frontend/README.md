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

## Styling

- `src/styles.scss` holds the design tokens as CSS variables: `:root` is light, `.dark` is dark. Use them through Tailwind classes (`bg-primary-soft`, `text-success`, `font-display`), not as raw colors.
- The dark theme is on when `<html>` has the `dark` class.

## spartan/ui components

Components are in `src/app/ui/<name>` and imported from `@spartan-ng/helm/<name>`. We own this code and have adapted some of it to the design, so don't regenerate an existing component without reviewing the diff.

To add a component, install the CLI temporarily. It isn't a dependency because it brings in Nx:

```bash
npm i --no-save @spartan-ng/cli@1
npx ng g @spartan-ng/cli:ui <name>
npm ci
```

`components.json` configures the CLI. It skips components already listed in the `paths` of `tsconfig.json`, so keep those entries explicit.
