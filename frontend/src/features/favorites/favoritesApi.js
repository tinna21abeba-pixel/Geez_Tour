import { apiClient } from '../../services/apiClient';

export const favoritesApi = {
  getFavorites: (type = '') =>
    apiClient.get(type ? `/favorites?type=${encodeURIComponent(type)}` : '/favorites'),
  addFavorite: (type, id) => apiClient.put(`/favorites/${encodeURIComponent(type)}/${id}`),
  removeFavorite: (type, id) => apiClient.del(`/favorites/${encodeURIComponent(type)}/${id}`)
};
