import { apiClient } from '../../services/apiClient';

export const mediaApi = {
  getByOwner: (ownerType, ownerId) =>
    apiClient.get(`/media?ownerType=${encodeURIComponent(ownerType)}&ownerId=${encodeURIComponent(ownerId)}`),
  upload: ({ file, ownerType = 'Destination', ownerId, altText = '', isCover = false }) => {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('ownerType', ownerType);
    formData.append('ownerId', ownerId);
    if (altText) {
      formData.append('altText', altText);
    }
    formData.append('isCover', String(isCover));
    return apiClient.postForm('/media', formData);
  },
  setCover: (id) => apiClient.patch(`/media/${id}/cover`),
  remove: (id) => apiClient.del(`/media/${id}`)
};
