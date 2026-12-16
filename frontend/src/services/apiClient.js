const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5186/api/v1').replace(/\/+$/, '');
const API_ORIGIN = new URL(API_BASE_URL).origin;

async function request(url, options = {}) {
  const response = await fetch(url, {
    headers: {
      'Content-Type': 'application/json',
      ...(options.headers || {})
    },
    ...options
  });

  const contentType = response.headers.get('content-type') || '';
  const data = contentType.includes('application/json')
    ? await response.json()
    : await response.text();

  if (!response.ok) {
    const error = new Error(data?.detail || data?.title || `Request failed with status ${response.status}`);
    error.status = response.status;
    error.data = data;
    throw error;
  }

  return data;
}

export const apiClient = {
  get: (path) => request(`${API_BASE_URL}${path}`),
  post: (path, body) => request(`${API_BASE_URL}${path}`, { method: 'POST', body: JSON.stringify(body) }),
  put: (path, body) => request(`${API_BASE_URL}${path}`, { method: 'PUT', body: JSON.stringify(body) }),
  del: (path) => request(`${API_BASE_URL}${path}`, { method: 'DELETE' }),
  getHealth: async () => {
    const response = await fetch(`${API_ORIGIN}/health`);
    const data = await response.json();
    return {
      httpStatus: response.status,
      ...data
    };
  }
};
