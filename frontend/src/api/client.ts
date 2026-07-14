import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import type { AuthResponse } from '@/types/api';

const baseURL = import.meta.env.VITE_API_URL ?? 'http://localhost:5080/api/v1';
let accessToken: string | null = null;
let refreshPromise: Promise<string | null> | null = null;

export const api = axios.create({ baseURL, withCredentials: true, timeout: 20_000 });
export function setAccessToken(value: string | null): void { accessToken = value; }
export function getAccessToken(): string | null { return accessToken; }

api.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;
  return config;
});

async function refreshAccessToken(): Promise<string | null> {
  try {
    const response = await axios.post<AuthResponse>(`${baseURL}/auth/refresh`, {}, { withCredentials: true });
    setAccessToken(response.data.accessToken);
    window.dispatchEvent(new CustomEvent('auth:refreshed', { detail: response.data }));
    return response.data.accessToken;
  } catch {
    setAccessToken(null);
    window.dispatchEvent(new Event('auth:expired'));
    return null;
  }
}

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;
    const path = original?.url ?? '';
    if (error.response?.status !== 401 || !original || original._retry || path.includes('/auth/')) return Promise.reject(error);
    original._retry = true;
    refreshPromise ??= refreshAccessToken().finally(() => { refreshPromise = null; });
    const token = await refreshPromise;
    if (!token) return Promise.reject(error);
    original.headers.Authorization = `Bearer ${token}`;
    return api(original);
  },
);
