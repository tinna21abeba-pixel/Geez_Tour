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

export const foodsApi = {
  getDietaryTags: () => apiClient.get('/dietary-tags'),
  getFoods: (params = {}) => apiClient.get(`/foods${toQueryString(params)}`),
  getBySlug: (slug) => apiClient.get(`/foods/${encodeURIComponent(slug)}`)
};
