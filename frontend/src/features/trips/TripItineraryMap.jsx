import { useEffect, useMemo, useState } from 'react';
import L from 'leaflet';
import { Link } from 'react-router-dom';
import { MapContainer, Marker, Polyline, Popup, TileLayer, useMap } from 'react-leaflet';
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

const ETHIOPIA_CENTER = [9.145, 40.4897];
const TILE_URL = import.meta.env.VITE_MAP_TILE_URL || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';

export function getTripTargetPath(targetType, slug) {
  switch (targetType) {
    case 'Destination':
      return `/destinations/${slug}`;
    case 'Accommodation':
      return `/accommodations/${slug}`;
    case 'Restaurant':
      return `/restaurants/${slug}`;
    case 'Food':
      return `/foods/${slug}`;
    default:
      return '/destinations';
  }
}

function FitBoundsHelper({ points }) {
  const map = useMap();

  useEffect(() => {
    if (points.length === 1) {
      map.setView(points[0], 11);
    } else if (points.length > 1) {
      const bounds = L.latLngBounds(points);
      map.fitBounds(bounds, { padding: [36, 36], maxZoom: 12 });
    }
  }, [map, points]);

  return null;
}

export default function TripItineraryMap({ days = [] }) {
  const [selectedDayId, setSelectedDayId] = useState('all');

  const visibleDays = useMemo(
    () => (selectedDayId === 'all' ? days : days.filter((d) => d.id === selectedDayId)),
    [days, selectedDayId]
  );

  const stops = useMemo(() => {
    const list = [];
    visibleDays.forEach((day) => {
      (day.items || []).forEach((item) => {
        if (item.latitude !== null && item.latitude !== undefined && item.longitude !== null && item.longitude !== undefined) {
          list.push({
            ...item,
            dayNumber: day.dayNumber,
            dayTitle: day.title
          });
        }
      });
    });
    return list;
  }, [visibleDays]);

  const unpinnedCount = useMemo(() => {
    let count = 0;
    visibleDays.forEach((day) => {
      (day.items || []).forEach((item) => {
        if (item.latitude === null || item.latitude === undefined || item.longitude === null || item.longitude === undefined) {
          count += 1;
        }
      });
    });
    return count;
  }, [visibleDays]);

  const routePositions = useMemo(
    () => stops.map((stop) => [stop.latitude, stop.longitude]),
    [stops]
  );

  return (
    <section className="rounded-xl border border-stone-200 bg-white p-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold text-stone-900">Itinerary Map</h2>
          <p className="text-xs text-stone-600">
            {stops.length} mapped {stops.length === 1 ? 'stop' : 'stops'}
            {unpinnedCount > 0 ? ` (${unpinnedCount} culinary dish item${unpinnedCount === 1 ? '' : 's'} without fixed coordinates)` : ''}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setSelectedDayId('all')}
            className={`rounded-full px-3 py-1 text-xs font-semibold transition ${
              selectedDayId === 'all'
                ? 'bg-brand-green text-white'
                : 'border border-stone-200 bg-stone-50 text-stone-700 hover:bg-stone-100'
            }`}
          >
            All Days
          </button>
          {days.map((day) => (
            <button
              key={day.id}
              type="button"
              onClick={() => setSelectedDayId(day.id)}
              className={`rounded-full px-3 py-1 text-xs font-semibold transition ${
                selectedDayId === day.id
                  ? 'bg-brand-green text-white'
                  : 'border border-stone-200 bg-stone-50 text-stone-700 hover:bg-stone-100'
              }`}
            >
              Day {day.dayNumber}
            </button>
          ))}
        </div>
      </div>

      <div className="mt-4 h-[380px] overflow-hidden rounded-lg border border-stone-200">
        <MapContainer center={ETHIOPIA_CENTER} zoom={6} className="h-full w-full">
          <TileLayer
            attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
            url={TILE_URL}
          />
          <FitBoundsHelper points={routePositions} />

          {routePositions.length > 1 && (
            <Polyline positions={routePositions} pathOptions={{ color: '#1B4332', weight: 3, dashArray: '6 6' }} />
          )}

          {stops.map((stop, index) => {
            const imageSrc = resolveMediaUrl(stop.imageUrl);
            const directionsUrl = `https://www.google.com/maps/dir/?api=1&destination=${stop.latitude},${stop.longitude}`;
            return (
              <Marker key={stop.id} position={[stop.latitude, stop.longitude]}>
                <Popup>
                  <div className="min-w-[200px] max-w-[230px]">
                    {imageSrc && (
                      <img
                        src={imageSrc}
                        alt={stop.imageAlt || stop.title}
                        className="mb-2 h-24 w-full rounded object-cover"
                      />
                    )}
                    <p className="text-[11px] font-bold uppercase text-brand-earth">
                      Stop {index + 1} · Day {stop.dayNumber} · {stop.targetType}
                    </p>
                    <h3 className="mt-1 text-sm font-bold text-stone-900">{stop.title}</h3>
                    {stop.startTime && (
                      <p className="mt-0.5 text-xs font-medium text-brand-green">Time: {stop.startTime}</p>
                    )}
                    {stop.notes && (
                      <p className="mt-1 text-xs text-stone-600">{stop.notes}</p>
                    )}
                    <div className="mt-2 flex flex-wrap gap-3 text-xs font-semibold">
                      <Link
                        to={getTripTargetPath(stop.targetType, stop.slug)}
                        className="text-brand-green hover:underline"
                      >
                        Details
                      </Link>
                      <a
                        href={directionsUrl}
                        target="_blank"
                        rel="noreferrer"
                        className="text-brand-earth hover:underline"
                      >
                        Directions
                      </a>
                    </div>
                  </div>
                </Popup>
              </Marker>
            );
          })}
        </MapContainer>
      </div>
    </section>
  );
}
