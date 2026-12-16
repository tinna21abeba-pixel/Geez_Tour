const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5186/api/v1').replace(/\/+$/, '');
const API_ORIGIN = new URL(API_BASE_URL).origin;
const AUTH_STORAGE_KEY = 'geez_tour_auth';

const listeners = new Set();
let refreshPromise = null;

function notifyListeners(auth) {
  listeners.forEach((listener) => listener(auth));
}

export function resolveMediaUrl(url) {
  if (!url) {
    return '';
  }
  if (url.startsWith('/')) {
    return `${API_ORIGIN}${url}`;
  }
  return url;
}

export const authStorage = {
  get() {
    try {
      const raw = localStorage.getItem(AUTH_STORAGE_KEY);
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  },
  set(auth) {
    if (auth) {
      localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(auth));
    } else {
      localStorage.removeItem(AUTH_STORAGE_KEY);
    }
    notifyListeners(auth);
  },
  clear() {
    localStorage.removeItem(AUTH_STORAGE_KEY);
    notifyListeners(null);
  },
  subscribe(listener) {
    listeners.add(listener);
    return () => listeners.delete(listener);
  }
};

async function parseResponse(response) {
  const contentType = response.headers.get('content-type') || '';
  if (response.status === 204) {
    return null;
  }
  return contentType.includes('application/json') || contentType.includes('application/problem+json')
    ? response.json()
    : response.text();
}

async function refreshAccessToken() {
  const current = authStorage.get();
  if (!current?.refreshToken) {
    authStorage.clear();
    return null;
  }

  if (!refreshPromise) {
    refreshPromise = fetch(`${API_BASE_URL}/auth/refresh`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken: current.refreshToken })
    })
      .then(async (response) => {
        if (!response.ok) {
          authStorage.clear();
          return null;
        }
        const data = await parseResponse(response);
        authStorage.set(data);
        return data;
      })
      .catch(() => {
        authStorage.clear();
        return null;
      })
      .finally(() => {
        refreshPromise = null;
      });
  }

  return refreshPromise;
}

async function request(path, options = {}, allowRefresh = true) {
  const auth = authStorage.get();
  const isFormData = options.body instanceof FormData;
  const headers = {
    ...(isFormData ? {} : { 'Content-Type': 'application/json' }),
    ...(options.headers || {})
  };

  if (auth?.accessToken) {
    headers.Authorization = `Bearer ${auth.accessToken}`;
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers
  });

  const isAuthEndpoint = path.startsWith('/auth/');
  if (response.status === 401 && allowRefresh && !isAuthEndpoint && auth?.refreshToken) {
    const refreshed = await refreshAccessToken();
    if (refreshed?.accessToken) {
      return request(path, options, false);
    }
  }

  const data = await parseResponse(response);

  if (!response.ok) {
    const error = new Error(data?.detail || data?.title || `Request failed with status ${response.status}`);
    error.status = response.status;
    error.data = data;
    throw error;
  }

  return data;
}

export const apiClient = {
  get: (path) => request(path),
  post: (path, body) => request(path, { method: 'POST', body: JSON.stringify(body) }),
  postForm: (path, formData) => request(path, { method: 'POST', body: formData }),
  put: (path, body) => request(path, { method: 'PUT', body: JSON.stringify(body) }),
  patch: (path, body) => request(path, { method: 'PATCH', body: body ? JSON.stringify(body) : undefined }),
  del: (path) => request(path, { method: 'DELETE' }),
  getHealth: async () => {
    const response = await fetch(`${API_ORIGIN}/health`);
    const data = await response.json();
    return {
      httpStatus: response.status,
      ...data
    };
  }
};
