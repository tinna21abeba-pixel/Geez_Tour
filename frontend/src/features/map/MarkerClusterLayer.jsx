import { useEffect } from 'react';
import L from 'leaflet';
import 'leaflet.markercluster';
import { useMap } from 'react-leaflet';
import markerIcon2x from 'leaflet/dist/images/marker-icon-2x.png';
import markerIcon from 'leaflet/dist/images/marker-icon.png';
import markerShadow from 'leaflet/dist/images/marker-shadow.png';
import { resolveMediaUrl } from '../../services/apiClient';

delete L.Icon.Default.prototype._getIconUrl;
L.Icon.Default.mergeOptions({
  iconRetinaUrl: markerIcon2x,
  iconUrl: markerIcon,
  shadowUrl: markerShadow
});

function escapeHtml(value) {
  return String(value || '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function buildPopupHtml(place) {
  const imageUrl = resolveMediaUrl(place.imageUrl);
  const directionsUrl = `https://www.google.com/maps/dir/?api=1&destination=${place.latitude},${place.longitude}`;
  const detailPath =
    place.type === 'accommodation'
      ? `/accommodations/${encodeURIComponent(place.slug)}`
      : place.type === 'restaurant'
        ? `/restaurants/${encodeURIComponent(place.slug)}`
        : `/destinations/${encodeURIComponent(place.slug)}`;
  const typeLabel =
    place.type === 'accommodation'
      ? 'Accommodation'
      : place.type === 'restaurant'
        ? 'Restaurant'
        : 'Attraction';
  const priceLine =
    place.type === 'accommodation' && place.priceMin !== null && place.priceMin !== undefined
      ? `<p style="margin:4px 0;font-size:12px;font-weight:600;color:#8C4A27;">${place.priceMin} - ${place.priceMax} ${escapeHtml(place.currency || 'USD')} / night</p>`
      : place.type === 'restaurant' && place.priceLevel
        ? `<p style="margin:4px 0;font-size:12px;font-weight:600;color:#8C4A27;">Price: ${'$'.repeat(place.priceLevel)}</p>`
        : '';
  const distanceLine =
    place.distanceKm !== null && place.distanceKm !== undefined
      ? `<p style="margin:4px 0;font-size:12px;font-weight:600;color:#1B4332;">Distance: ${place.distanceKm} km</p>`
      : '';

  const imageBlock = imageUrl
    ? `<img src="${escapeHtml(imageUrl)}" alt="${escapeHtml(place.imageAlt || place.name)}" style="width:100%;height:110px;object-fit:cover;border-radius:6px;margin-bottom:8px;" />`
    : '';

  return `
    <div style="min-width:210px;max-width:240px;font-family:system-ui,sans-serif;">
      ${imageBlock}
      <div style="font-size:11px;font-weight:700;text-transform:uppercase;color:#8C4A27;">
        ${typeLabel} · ${escapeHtml(place.category)} - ${escapeHtml(place.region)}
      </div>
      <h3 style="margin:4px 0;font-size:15px;font-weight:700;color:#1c1917;">
        ${escapeHtml(place.name)}
      </h3>
      <p style="margin:4px 0;font-size:12px;color:#57534e;line-height:1.4;">
        ${escapeHtml(place.summary)}
      </p>
      ${priceLine}
      ${distanceLine}
      <div style="margin-top:8px;display:flex;gap:10px;font-size:12px;font-weight:600;">
        <a href="${detailPath}" style="color:#1B4332;text-decoration:underline;">View Details</a>
        <a href="${directionsUrl}" target="_blank" rel="noreferrer" style="color:#8C4A27;text-decoration:underline;">Directions</a>
      </div>
    </div>
  `;
}

export default function MarkerClusterLayer({ places, onSelectPlace }) {
  const map = useMap();

  useEffect(() => {
    const clusterGroup = L.markerClusterGroup({
      showCoverageOnHover: false,
      maxClusterRadius: 45
    });

    places.forEach((place) => {
      const marker = L.marker([place.latitude, place.longitude]);
      marker.bindPopup(buildPopupHtml(place));
      marker.on('click', () => {
        if (onSelectPlace) {
          onSelectPlace(place);
        }
      });
      clusterGroup.addLayer(marker);
    });

    map.addLayer(clusterGroup);

    return () => {
      map.removeLayer(clusterGroup);
    };
  }, [map, places, onSelectPlace]);

  return null;
}
