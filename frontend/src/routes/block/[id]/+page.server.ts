import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch }) => {
  const apiBase = process.env.PUBLIC_API_URL ?? 'http://backend:8080';
  const res = await fetch(`${apiBase}/api/v1/pixels/${params.id}`);
  if (!res.ok) return { block: null };
  const block = await res.json();
  return { block };
};
