# Investigation & Evidence Client

React + TypeScript + Vite client for the Investigation and Evidence &amp; Clue backend services.

## Development Setup

Install dependencies:
```bash
npm install
```

Start development server:
```bash
npm run dev
```

The client runs on `http://localhost:5173` by default.

## Environment Variables

Create a `.env` file in this directory with:

```env
VITE_INVESTIGATION_API_URL=http://localhost:5000/api
VITE_EVIDENCE_API_URL=http://localhost:5001/api
```

## Building

```bash
npm run build
```

Outputs to `dist/`.

## Architecture

- **src/services/apiClient.ts**: HTTP client wrapper for Axios
- **src/context/**: AuthContext and LoadingContext for state management
- **src/hooks/**: useInvestigations and useEvidence custom hooks
- **src/pages/**: Login, investigation list, detail, and create pages
- **src/components/**: Reusable UI components
- **src/types/contracts.ts**: TypeScript interfaces for API contracts

## Authentication

The client accepts JWT tokens via a simple login page. Tokens are stored in localStorage and sent with each API request using Bearer authentication.
