import { apiClient } from '../../services/apiClient';

function toQueryString(params) {
  const searchParams = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      searchParams.set(key, String(value));
    }
  });
  const text = searchParams.toString();
  return text ? `?${text}` : '';
}

export const destinationsApi = {
  getRegions: () => apiClient.get('/regions'),
  getCategories: () => apiClient.get('/categories'),
  getDestinations: (params = {}) => apiClient.get(`/destinations${toQueryString(params)}`),
  getBySlug: (slug) => apiClient.get(`/destinations/${encodeURIComponent(slug)}`),
  getAdminDestinations: (params = {}) => apiClient.get(`/destinations/admin${toQueryString(params)}`),
  getAdminById: (id) => apiClient.get(`/destinations/admin/${id}`),
  create: (payload) => apiClient.post('/destinations', payload),
  update: (id, payload) => apiClient.put(`/destinations/${id}`, payload),
  updateStatus: (id, status) => apiClient.patch(`/destinations/${id}/status`, { status }),
  remove: (id) => apiClient.del(`/destinations/${id}`)
};
