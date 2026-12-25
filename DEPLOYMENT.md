# Deploying Aravind Nearest Branch Finder (Free Hosting)

This repository is pre-configured for **Render (free Docker API)** + **Cloudflare Pages (free Angular frontend)**.

---

## Step 1 — Remove Live API Key Before Pushing to GitHub

1. In `backend/BranchFinder.Api/appsettings.json`, reset `GoogleMaps:ApiKey` back to `"DEMO_KEY"`.
2. In **Google Cloud Console**, restrict your key to **Geocoding API** (and rotate it if this repo is public).
3. Push this folder to a **GitHub** repository (the `.gitignore` already excludes `bin/`, `obj/`, `node_modules/`, and `dist/`).

---

## Step 2 — Deploy the .NET 10 API on Render (Free)

1. Go to [render.com](https://render.com/) and sign in with GitHub.
2. Click **New → Blueprint** and select your repository.
   - Render detects `render.yaml` and `Dockerfile` automatically.
3. When prompted for **`GOOGLE_MAPS_API_KEY`**, paste your live Google Maps API key (or `"DEMO_KEY"` for mock mode).
4. Click **Apply** and wait for the Docker build to finish.
5. Copy your live backend URL (e.g. `https://aravind-branch-finder-api.onrender.com`).
6. Test it in the browser: `https://<your-api-url>/api/health` (and API docs at `/scalar/v1`).

> **Note:** On Render's free tier, the API sleeps after inactivity (first request wakes up in ~30–60s), and edits to `patients.json` / `geocode-cache.json` reset whenever the container restarts or redeploys.

---

## Step 3 — Update Production API URL

Update `frontend/src/environments/environment.production.ts` with your real Render URL (keeping `/api` at the end):

```ts
export const environment = {
  production: true,
  apiBaseUrl: 'https://<your-api-url>/api',
};
```

Commit and push that change to GitHub.

---

## Step 4 — Deploy Angular 22 Frontend on Cloudflare Pages (Free)

1. Go to [dash.cloudflare.com](https://dash.cloudflare.com/) → **Workers & Pages → Create → Pages → Connect to Git**.
2. Select your GitHub repository.
3. Configure build settings:
   - **Root directory:** `frontend`
   - **Framework preset:** `Angular` (or `None`)
   - **Build command:** `npm run build`
   - **Build output directory:** `dist/frontend/browser`
4. Click **Save and Deploy**.
5. Once complete, Cloudflare gives you a free HTTPS URL like `https://aravind-branch-finder.pages.dev`.

`frontend/public/_redirects` is already included for SPA routing support.
