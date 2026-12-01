# MPFT Clinic Space: web app

The React + TypeScript front end (Vite, Tailwind CSS, React Router), styled to the NHS Design System.

Setup, how to run it with the API, sample logins and design decisions are in the **[main README](../README.md)**.

Useful commands, from this folder:

```powershell
npm install        # install packages
npm run dev        # run on http://localhost:5173 (needs the API on port 5179)
npm run build      # type check and production build
npm run lint       # ESLint
```

| Folder | What is in it |
|---|---|
| `src/pages` | One file per screen |
| `src/components` | Shared pieces: layout, form fields, error summary, status tag, buttons |
| `src/services` | All calls to the API, one file per area |
| `src/context` | The signed-in user, shared with every screen |
| `src/utils` | Date formatting and the page-title helper |
