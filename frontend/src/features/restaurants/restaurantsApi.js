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

export const restaurantsApi = {
  getCuisines: () => apiClient.get('/cuisines'),
  getRestaurants: (params = {}) => apiClient.get(`/restaurants${toQueryString(params)}`),
  getBySlug: (slug) => apiClient.get(`/restaurants/${encodeURIComponent(slug)}`)
};
