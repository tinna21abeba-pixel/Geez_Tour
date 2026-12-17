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

export const mapApi = {
  getPlaces: ({ bbox, types } = {}) =>
    apiClient.get(`/map/places${toQueryString({ bbox, types })}`),
  getNearbyByDestination: (destinationId, { type, radiusKm = 20 } = {}) =>
    apiClient.get(`/destinations/${destinationId}/nearby${toQueryString({ type, radiusKm })}`),
  getNearbyByCoordinates: ({ lat, lng, type, radiusKm = 20 }) =>
    apiClient.get(`/map/nearby${toQueryString({ lat, lng, type, radiusKm })}`)
};
