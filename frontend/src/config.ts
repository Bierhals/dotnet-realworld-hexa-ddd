export const CONFIG = {
  // Empty by default: the API is then reached at /api on the frontend's own origin.
  API_HOST: (import.meta.env.VITE_API_HOST as string | undefined) ?? '',
}
