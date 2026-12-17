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

export const accommodationsApi = {
  getFacilities: () => apiClient.get('/facilities'),
  getAccommodations: (params = {}) => apiClient.get(`/accommodations${toQueryString(params)}`),
  getBySlug: (slug) => apiClient.get(`/accommodations/${encodeURIComponent(slug)}`),
  getAdminAccommodations: (params = {}) => apiClient.get(`/accommodations/admin${toQueryString(params)}`),
  getAdminById: (id) => apiClient.get(`/accommodations/admin/${id}`),
  create: (payload) => apiClient.post('/accommodations', payload),
  update: (id, payload) => apiClient.put(`/accommodations/${id}`, payload),
  updateStatus: (id, status) => apiClient.patch(`/accommodations/${id}/status`, { status }),
  remove: (id) => apiClient.del(`/accommodations/${id}`)
};
