import { apiClient } from '../../services/apiClient';

export const tripsApi = {
  getMyTrips() {
    return apiClient.get('/trips');
  },
  getTripById(id) {
    return apiClient.get(`/trips/${id}`);
  },
  getSharedTrip(token) {
    return apiClient.get(`/trips/shared/${encodeURIComponent(token)}`);
  },
  createTrip(payload) {
    return apiClient.post('/trips', payload);
  },
  updateTrip(id, payload) {
    return apiClient.put(`/trips/${id}`, payload);
  },
  updateShare(id, payload) {
    return apiClient.post(`/trips/${id}/share`, payload);
  },
  deleteTrip(id) {
    return apiClient.delete(`/trips/${id}`);
  },
  addDay(tripId, payload) {
    return apiClient.post(`/trips/${tripId}/days`, payload);
  },
  updateDay(tripId, dayId, payload) {
    return apiClient.put(`/trips/${tripId}/days/${dayId}`, payload);
  },
  deleteDay(tripId, dayId) {
    return apiClient.delete(`/trips/${tripId}/days/${dayId}`);
  },
  addItem(tripId, dayId, payload) {
    return apiClient.post(`/trips/${tripId}/days/${dayId}/items`, payload);
  },
  updateItem(tripId, itemId, payload) {
    return apiClient.put(`/trips/${tripId}/items/${itemId}`, payload);
  },
  reorderDayItems(tripId, dayId, itemIds) {
    return apiClient.put(`/trips/${tripId}/days/${dayId}/items/reorder`, { itemIds });
  },
  deleteItem(tripId, itemId) {
    return apiClient.delete(`/trips/${tripId}/items/${itemId}`);
  }
};
